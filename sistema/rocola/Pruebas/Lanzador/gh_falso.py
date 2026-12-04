#!/usr/bin/env python3
# UN GITHUB DE MENTIRA para probar rocola-actualiza sin internet ni llaves (lo arranca prueba.sh, fuera de la raiz de prueba;
# los guiones de dentro lo llaman con ROCOLA_API=http://127.0.0.1:PUERTO). Lee y escribe en la carpeta que se le da (dentro de la raiz de
# prueba, /gh):
#   releases.json     las versiones del repositorio de la rocola (GET .../releases); assets/ID, sus archivos
#   api.log           cada peticion (METODO RUTA)
#   lento             (4-12-2026) si existe, los archivos de assets/ se mandan a tantos BYTES POR SEGUNDO como diga (para ver el progreso moverse)
#   uso: gh_falso.py CARPETA ARCHIVO_DEL_PUERTO
import json, os, sys, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

D = sys.argv[1]

class G(BaseHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def apunta(self):
        with open(os.path.join(D, "api.log"), "a") as f:
            f.write(self.command + " " + self.path + "\n")

    def manda(self, codigo, cuerpo=None, cab=None):
        b = b"" if cuerpo is None else (cuerpo if isinstance(cuerpo, bytes) else json.dumps(cuerpo).encode())
        self.send_response(codigo)
        for k, v in (cab or {}).items():
            self.send_header(k, v)
        self.send_header("Content-Length", str(len(b)))
        self.end_headers()
        self.wfile.write(b)

    def do_GET(self):
        self.apunta()
        p = self.path.split("?")[0]
        if p.endswith("/releases"):
            f = os.path.join(D, "releases.json")
            return self.manda(200, open(f, "rb").read() if os.path.exists(f) else b"[]")
        if "/releases/assets/" in p:
            f = os.path.join(D, "assets", p.rsplit("/", 1)[1])
            if not os.path.exists(f):
                return self.manda(404)
            datos = open(f, "rb").read()
            lento = os.path.join(D, "lento")
            bps = int(open(lento).read().strip() or "0") if os.path.exists(lento) else 0
            if bps <= 0:
                return self.manda(200, datos)
            try:
                self.send_response(200)
                self.send_header("Content-Length", str(len(datos)))
                self.end_headers()
                for i in range(0, len(datos), 16384):
                    self.wfile.write(datos[i:i + 16384])
                    self.wfile.flush()
                    time.sleep(16384.0 / bps)
            except (BrokenPipeError, ConnectionResetError):
                pass
            return
        if p.count("/") == 3 and p.startswith("/repos/"):
            return self.manda(200, {"full_name": p[7:]})
        return self.manda(404, {"message": "Not Found"})

s = ThreadingHTTPServer(("127.0.0.1", 0), G)
open(sys.argv[2], "w").write(str(s.server_address[1]))
s.serve_forever()
