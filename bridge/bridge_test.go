package main

import (
	"bufio"
	"bytes"
	"crypto/tls"
	"crypto/x509"
	"fmt"
	"io"
	"net"
	"net/http"
	"net/http/httptest"
	"net/url"
	"os"
	"strings"
	"sync"
	"sync/atomic"
	"testing"
	"time"
)

// trust makes the bridge accept the certificate of a test server. Call it before
// newHandler, which reads extraRoots once.
func trust(t *testing.T, server *httptest.Server) {
	t.Helper()
	pool := x509.NewCertPool()
	pool.AddCert(server.Certificate())
	extraRoots = pool
	t.Cleanup(func() { extraRoots = nil })
}

func mustURL(t *testing.T, raw string) *url.URL {
	t.Helper()
	parsed, err := url.Parse(raw)
	if err != nil {
		t.Fatalf("parse %q: %v", raw, err)
	}
	return parsed
}

// newFront starts the bridge in front of upstream and returns a server the test
// can talk plain HTTP to, exactly as the app does.
func newFront(t *testing.T, upstream *httptest.Server) *httptest.Server {
	t.Helper()
	handler, err := newHandler(mustURL(t, upstream.URL))
	if err != nil {
		t.Fatalf("newHandler: %v", err)
	}
	front := httptest.NewServer(handler)
	t.Cleanup(front.Close)
	return front
}

func TestForwardsMethodPathQueryHeadersAndBody(t *testing.T) {
	type received struct {
		method string
		uri    string
		auth   string
		custom string
		body   string
	}
	var got received
	upstream := httptest.NewTLSServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		body, _ := io.ReadAll(r.Body)
		got = received{
			method: r.Method,
			uri:    r.RequestURI,
			auth:   r.Header.Get("X-Authorization"),
			custom: r.Header.Get("X-Test-Header"),
			body:   string(body),
		}
		w.WriteHeader(http.StatusOK)
		_, _ = w.Write([]byte("upstream ok"))
	}))
	defer upstream.Close()
	trust(t, upstream)

	front := newFront(t, upstream)

	request, err := http.NewRequest(http.MethodPost, front.URL+"/v2/friends/search?gt=Ayin&lang=en", strings.NewReader(`{"hello":"body"}`))
	if err != nil {
		t.Fatalf("build request: %v", err)
	}
	request.Header.Set("X-Authorization", "key-123")
	request.Header.Set("X-Test-Header", "custom-value")

	response, err := front.Client().Do(request)
	if err != nil {
		t.Fatalf("request through bridge: %v", err)
	}
	defer response.Body.Close()
	body, _ := io.ReadAll(response.Body)

	if response.StatusCode != http.StatusOK {
		t.Fatalf("status = %d, want 200", response.StatusCode)
	}
	if string(body) != "upstream ok" {
		t.Fatalf("body = %q, want %q", body, "upstream ok")
	}
	if got.method != http.MethodPost {
		t.Errorf("method = %q, want POST", got.method)
	}
	if got.uri != "/v2/friends/search?gt=Ayin&lang=en" {
		t.Errorf("request URI = %q, want the original path and query", got.uri)
	}
	if got.auth != "key-123" {
		t.Errorf("X-Authorization = %q, want it forwarded untouched", got.auth)
	}
	if got.custom != "custom-value" {
		t.Errorf("X-Test-Header = %q, want it forwarded", got.custom)
	}
	if got.body != `{"hello":"body"}` {
		t.Errorf("body = %q, want the exact request body", got.body)
	}
}

func TestStreamsLargeResponseWithoutBuffering(t *testing.T) {
	const firstChunk = 64 * 1024
	const totalSize = 8 * 1024 * 1024

	payload := make([]byte, totalSize)
	for i := range payload {
		payload[i] = byte(i % 251)
	}

	released := make(chan struct{})
	var releaseOnce sync.Once
	release := func() { releaseOnce.Do(func() { close(released) }) }
	defer release()

	upstream := httptest.NewTLSServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		_, _ = w.Write(payload[:firstChunk])
		w.(http.Flusher).Flush()
		// Nothing more is sent until the client has proven it received the start.
		<-released
		_, _ = w.Write(payload[firstChunk:])
	}))
	defer upstream.Close()
	trust(t, upstream)

	front := newFront(t, upstream)

	response, err := front.Client().Get(front.URL + "/v2/presence/2533274799999999")
	if err != nil {
		t.Fatalf("request through bridge: %v", err)
	}
	defer response.Body.Close()

	head := make([]byte, firstChunk)
	type readResult struct {
		err error
	}
	done := make(chan readResult, 1)
	go func() {
		_, err := io.ReadFull(response.Body, head)
		done <- readResult{err: err}
	}()

	select {
	case result := <-done:
		if result.err != nil {
			t.Fatalf("reading the first chunk: %v", result.err)
		}
	case <-time.After(20 * time.Second):
		t.Fatal("the bridge buffered the response: the first chunk was not readable before the upstream finished")
	}

	release()

	rest, err := io.ReadAll(response.Body)
	if err != nil {
		t.Fatalf("reading the rest of the body: %v", err)
	}

	complete := append(head, rest...)
	if len(complete) != totalSize {
		t.Fatalf("body length = %d, want %d", len(complete), totalSize)
	}
	if !bytes.Equal(complete, payload) {
		t.Fatal("streamed body differs from what the upstream sent")
	}
}

// Go is chosen for this helper because its TLS stack does 1.3 on Windows 10,
// where Schannel does not. This test fails if that stops being true.
func TestNegotiatesTLS13(t *testing.T) {
	versions := make(chan uint16, 1)
	upstream := httptest.NewUnstartedServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		if r.TLS != nil {
			versions <- r.TLS.Version
		}
		_, _ = w.Write([]byte("ok"))
	}))
	upstream.TLS = &tls.Config{MinVersion: tls.VersionTLS13, MaxVersion: tls.VersionTLS13}
	upstream.StartTLS()
	defer upstream.Close()
	trust(t, upstream)

	front := newFront(t, upstream)

	response, err := front.Client().Get(front.URL + "/v2/presence/1")
	if err != nil {
		t.Fatalf("request through bridge: %v", err)
	}
	defer response.Body.Close()
	_, _ = io.Copy(io.Discard, response.Body)

	if response.StatusCode != http.StatusOK {
		t.Fatalf("status = %d, want 200", response.StatusCode)
	}

	select {
	case version := <-versions:
		if version != tls.VersionTLS13 {
			t.Fatalf("negotiated TLS version 0x%04x, want TLS 1.3", version)
		}
	case <-time.After(5 * time.Second):
		t.Fatal("the upstream handler never ran")
	}
}

// The request log reports the version the helper actually negotiated upstream. That
// line is how a Windows 11 run proves the bridge really used TLS 1.3 instead of
// falling back to 1.2, so it is checked against a 1.3-only server.
func TestLogReportsNegotiatedTLSVersion(t *testing.T) {
	var logs bytes.Buffer
	logWriter = &logs
	t.Cleanup(func() { logWriter = os.Stderr })

	upstream := httptest.NewUnstartedServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		_, _ = w.Write([]byte("ok"))
	}))
	upstream.TLS = &tls.Config{MinVersion: tls.VersionTLS13, MaxVersion: tls.VersionTLS13}
	upstream.StartTLS()
	defer upstream.Close()
	trust(t, upstream)

	front := newFront(t, upstream)
	response, err := front.Client().Get(front.URL + "/v2/presence/42")
	if err != nil {
		t.Fatalf("request through bridge: %v", err)
	}
	defer response.Body.Close()
	_, _ = io.Copy(io.Discard, response.Body)

	if !strings.Contains(logs.String(), "GET /v2/presence/42 tls1.3") {
		t.Fatalf("log = %q, want the negotiated TLS 1.3 version", logs.String())
	}
}

func TestAPIKeyIsNeverLogged(t *testing.T) {
	var logs bytes.Buffer
	logWriter = &logs
	t.Cleanup(func() { logWriter = os.Stderr })

	upstream := httptest.NewTLSServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		_, _ = w.Write([]byte(`{"code":200}`))
	}))
	defer upstream.Close()
	trust(t, upstream)

	front := newFront(t, upstream)

	const secret = "sk-live-DEADBEEF-NOT-A-REAL-KEY"
	request, err := http.NewRequest(http.MethodGet, front.URL+"/v2/presence/2533274799999999", nil)
	if err != nil {
		t.Fatalf("build request: %v", err)
	}
	request.Header.Set("X-Authorization", secret)

	response, err := front.Client().Do(request)
	if err != nil {
		t.Fatalf("request through bridge: %v", err)
	}
	defer response.Body.Close()
	_, _ = io.Copy(io.Discard, response.Body)

	logged := logs.String()
	if strings.Contains(logged, secret) {
		t.Fatalf("the API key reached the log output: %q", logged)
	}
	if strings.Contains(logged, "X-Authorization") {
		t.Fatalf("a header name reached the log output: %q", logged)
	}
	if !strings.Contains(logged, "GET /v2/presence/2533274799999999") {
		t.Fatalf("expected a method and path line, got %q", logged)
	}
}

func TestRejectsAbsoluteFormRequestForAnotherHost(t *testing.T) {
	var hits int32
	upstream := httptest.NewTLSServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		atomic.AddInt32(&hits, 1)
		_, _ = w.Write([]byte("should not be reached"))
	}))
	defer upstream.Close()
	trust(t, upstream)

	front := newFront(t, upstream)

	conn, err := net.Dial("tcp", front.Listener.Addr().String())
	if err != nil {
		t.Fatalf("dial bridge: %v", err)
	}
	defer conn.Close()

	// Proxy style request line: the client asks the bridge to fetch another host.
	if _, err := fmt.Fprintf(conn, "GET http://example.invalid/steal HTTP/1.1\r\nHost: example.invalid\r\n\r\n"); err != nil {
		t.Fatalf("write request: %v", err)
	}

	response, err := http.ReadResponse(bufio.NewReader(conn), nil)
	if err != nil {
		t.Fatalf("read response: %v", err)
	}
	defer response.Body.Close()

	if response.StatusCode != http.StatusBadRequest {
		t.Fatalf("status = %d, want 400", response.StatusCode)
	}
	if got := atomic.LoadInt32(&hits); got != 0 {
		t.Fatalf("upstream was dialed %d times, want 0", got)
	}
}

func TestServeRefusesNonLoopbackListenAddress(t *testing.T) {
	handler, err := newHandler(mustURL(t, "https://api.xbl.io"))
	if err != nil {
		t.Fatalf("newHandler: %v", err)
	}

	if err := serve("0.0.0.0:0", handler); err == nil {
		t.Fatal("serve accepted a non-loopback address")
	}
	if err := serve(":0", handler); err == nil {
		t.Fatal("serve accepted a wildcard address")
	}
}
