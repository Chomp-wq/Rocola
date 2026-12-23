# corta.py PUERTO DESTINO PATRON BANDERA: un paso entre la rocola y la API falsa; mientras exista BANDERA, lo que case con PATRON contesta 200 con el JSON cortado a la mitad
import http.server, os, re, sys, urllib.error, urllib.request
puerto, destino, patron, bandera = int(sys.argv[1]), sys.argv[2], re.compile(sys.argv[3]), sys.argv[4]
abre = urllib.request.build_opener(urllib.request.ProxyHandler({}))
class Paso(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        q = urllib.request.Request('http://127.0.0.1:' + destino + self.path, headers={k: v for k, v in self.headers.items() if k.lower() in ('authorization', 'user-agent')})
        try: r = abre.open(q); cod, b, c = r.status, r.read(), r.headers
        except urllib.error.HTTPError as e: cod, b, c = e.code, e.read(), e.headers
        if cod == 200 and patron.search(self.path) and os.path.exists(bandera): b = b[:len(b) // 2]; print('CORTADA', self.path.split('?')[0], flush=True)
        self.send_response(cod); self.send_header('Content-Length', str(len(b)))
        for k in ('Content-Type', 'Retry-After'):
            if c.get(k): self.send_header(k, c[k])
        self.end_headers(); self.wfile.write(b)
    def log_message(self, *a): pass
http.server.ThreadingHTTPServer(('127.0.0.1', puerto), Paso).serve_forever()
