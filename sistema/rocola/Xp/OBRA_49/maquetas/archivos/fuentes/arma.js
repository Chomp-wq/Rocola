// Saca las imagenes «prop-*.jpg» de la maqueta: abre ventana.html (la propuesta dibujada) sobre la captura real base.png y fotografia 1024x768.
// Uso: node arma.js CARPETA_DE_CAPTURAS CARPETA_DE_SALIDA [ox oy]   (ox, oy: donde cae la ventana de Ctrl+F3 en la captura base)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const [caps, out, ox = '0', oy = '0'] = process.argv.slice(2);
const aqui = __dirname;
const escenas = ['usb-raiz', 'usb-disco', 'datos', 'datos-llave', 'menu', 'papelera', 'sin-raton', 'sin-raton-lug', 'copia-pregunta', 'copia-progreso',
  'copia-resumen', 'copia-resumen-falla', 'gris-sinusb', 'gris-sinsitio', 'gris-sinrevisar', 'gris-solouso'];
(async () => {
  const base = path.join(caps, 'hoy-datos.png');
  if (fs.existsSync(base)) fs.copyFileSync(base, path.join(aqui, 'base.png'));
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1024, height: 768 } });
  for (const e of escenas) {
    await p.goto('file://' + path.join(aqui, 'ventana.html') + `?e=${e}&ox=${ox}&oy=${oy}`);
    await p.waitForTimeout(150);
    await p.screenshot({ path: path.join(out, `prop-${e}.jpg`), type: 'jpeg', quality: 85 });
  }
  await b.close();
})();
