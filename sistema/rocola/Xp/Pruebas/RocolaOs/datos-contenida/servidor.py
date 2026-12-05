#!/usr/bin/env python3
# servidor.py PUERTO REGISTRO: un servidor que contesta 404 a todo y apunta cada peticion (metodo y ruta) en REGISTRO. Hace de catalogo, de Cover Art Archive
# y de API de Spotify falsos: lo que importa es SI la rocola pregunta.
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
log = open(sys.argv[2], "a", buffering=1)
class H(BaseHTTPRequestHandler):
    def _r(self):
        log.write("%s %s\n" % (self.command, self.path))
        n = int(self.headers.get("Content-Length") or 0)
        if n: self.rfile.read(n)
        self.send_response(404); self.send_header("Content-Length", "2"); self.end_headers(); self.wfile.write(b"{}")
    do_GET = do_POST = do_HEAD = do_PUT = _r
    def log_message(self, *a): pass
ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), H).serve_forever()
