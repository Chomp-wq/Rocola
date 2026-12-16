// La firma de T1 hecha con el MISMO JavaScript que sirve la rocola (se saca de la pagina /s/ o /e/ que se guardo): asi la prueba firma como el telefono.
//   node firma.js PAGINA.html LLAVE METODO DESTINO NUMERO      -> la firma (hex)
//   node firma.js PAGINA.html LLAVE qr NUMERO HEX                -> los bits del QR del encargado, descifrados (hex)
const fs = require('fs');
const a = process.argv.slice(2), s = fs.readFileSync(a[0], 'utf8');
const i = s.indexOf('var T55K='), j = s.indexOf('(function(){var h=location.hash', i);
if (i < 0 || j < 0) { console.error('la pagina no trae la firma'); process.exit(2); }
eval(s.slice(i, j));
const K = t55sha(t55bytes(a[1]));
if (a[2] === 'qr') {
  const h = a[4], b = []; for (let k = 0; k < h.length; k += 2) b.push(parseInt(h.substr(k, 2), 16));
  for (let k = 0; k * 32 < b.length; k++) { const f = t55hmac(K, t55bytes('qr\n' + a[3] + '\n' + k)); for (let x = 0; x < 32 && k * 32 + x < b.length; x++) b[k * 32 + x] ^= f[x]; }
  process.stdout.write(t55hex(b));
} else process.stdout.write(t55hex(t55hmac(K, t55bytes(a[2] + '\n' + a[3] + '\n' + a[4]))));
