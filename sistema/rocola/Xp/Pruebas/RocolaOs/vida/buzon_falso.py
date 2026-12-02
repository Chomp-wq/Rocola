#!/usr/bin/env python3
# UN GITHUB DE MENTIRA PARA «ROCOLA EN CASA» (paquete V, 2-12-2026): lo que Resumen/Buzon leen en crudo (Accept ...raw): rocola/estado.json,
# rocola/respuestas.json y casa/ordenes.json del buzon, las versiones publicadas (releases.json) y lo demas vacio; guarda en ordenes.json lo
# que Rocola en casa escribe (PUT). uso: buzon_falso.py CARPETA ARCHIVO_DEL_PUERTO
import base64, hashlib, json, os, sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
D = sys.argv[1]

class G(BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def manda(self, codigo, cuerpo=b"", tipo="application/json"):
        b = cuerpo if isinstance(cuerpo, bytes) else json.dumps(cuerpo).encode()
        self.send_response(codigo); self.send_header("Content-Type", tipo); self.send_header("Content-Length", str(len(b))); self.end_headers(); self.wfile.write(b)
    def do_GET(self):
        p = self.path.split("?")[0]
        if "/contents/" in p:
            r = p.split("/contents/", 1)[1]
            f = {"casa/ordenes.json": "ordenes.json"}.get(r, os.path.join("repo", r))
            f = os.path.join(D, f)
            if os.path.isfile(f):
                t = open(f, "rb").read()
                if "raw" in (self.headers.get("Accept") or ""): return self.manda(200, t, "text/plain")
                return self.manda(200, {"content": base64.b64encode(t).decode(), "sha": hashlib.sha1(t).hexdigest()})
            if r == "rocola/archivos": return self.manda(200, [])
            return self.manda(404, {"message": "Not Found"})
        if p.endswith("/releases"):
            f = os.path.join(D, "releases.json"); return self.manda(200, open(f, "rb").read() if os.path.exists(f) else b"[]")
        if p.endswith("/runs") or "/actions/runs" in p: return self.manda(200, {"workflow_runs": []})
        return self.manda(200, {"full_name": p, "permissions": {"push": True}})
    def do_PUT(self):
        n = int(self.headers.get("Content-Length", "0")); j = json.loads(self.rfile.read(n) or b"{}")
        r = self.path.split("/contents/", 1)[1]
        f = os.path.join(D, "ordenes.json" if r == "casa/ordenes.json" else os.path.join("repo", r))
        os.makedirs(os.path.dirname(f), exist_ok=True); open(f, "wb").write(base64.b64decode(j.get("content", "")))
        self.manda(201, {"content": {"sha": "x"}})

s = ThreadingHTTPServer(("127.0.0.1", 0), G)
open(sys.argv[2], "w").write(str(s.server_address[1])); s.serve_forever()
