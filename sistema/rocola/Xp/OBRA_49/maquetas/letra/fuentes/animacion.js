// La animacion de la maqueta de la letra: tres formas de encender las palabras (A, B, C) con los versos INVENTADOS de abajo.
// El tiempo de cada palabra se ESTIMA como lo haria la rocola: el tiempo del verso (desde que empieza hasta el siguiente menos un respiro)
// repartido entre sus palabras segun sus silabas.
(function () {
  var VERSOS = [
    { t: 0.5, x: "Una luz de papel se enciende en la esquina" },
    { t: 5.0, x: "y el rio dorado nos lleva despacio" },
    { t: 9.5, x: "cada nota que pasa se queda en la mesa" },
    { t: 14.5, x: "mientras todos aplauden la ultima ronda" },
    { t: 19.5, x: "luna de ceniza, vuelve a sonar" },
    { t: 24.0, x: "que la noche es larga y el vaso no acaba" },
    { t: 29.0, x: "" }
  ];
  var VUELTA = 31;           // segundos antes de empezar de nuevo
  var RESPIRO = 0.4;         // lo que el cantante calla antes del siguiente renglon (estimado)
  var AFIRMA = ["A", "B", "C"];

  function silabas(p) {      // cuenta grupos de vocales: sirve de sobra para repartir tiempo
    var s = p.toLowerCase().replace(/[^a-záéíóúüñ]/g, "");
    if (!s) return 1;
    var m = s.match(/[aeiouáéíóúü]+/g);
    var n = m ? m.length : 1;
    return Math.max(1, n);
  }
  function reparto(v, fin) { // tiempos estimados de cada palabra del verso
    var pal = v.x.split(/\s+/).filter(Boolean), pesos = pal.map(function (p) { return silabas(p) + 0.25; }), tot = 0, i;
    for (i = 0; i < pesos.length; i++) tot += pesos[i];
    var t = v.t, out = [];
    for (i = 0; i < pal.length; i++) { var d = (fin - v.t) * pesos[i] / tot; out.push({ p: pal[i], a: t, b: t + d }); t += d; }
    return out;
  }
  var fines = VERSOS.map(function (v, i) { return i + 1 < VERSOS.length ? VERSOS[i + 1].t - RESPIRO : v.t + 4; });
  var tiempos = VERSOS.map(function (v, i) { return v.x ? reparto(v, fines[i]) : []; });

  var marcos = [];
  AFIRMA.forEach(function (f) {
    var el = document.getElementById("anim" + f); if (!el) return;
    var col = el.querySelector(".col"), pista = document.createElement("div"); pista.className = "pista"; col.appendChild(pista);
    var vs = VERSOS.map(function (v, i) {
      var d = document.createElement("div"); d.className = "v sombra";
      tiempos[i].forEach(function (w) { var s = document.createElement("span"); s.className = "w"; s.textContent = w.p; d.appendChild(s); });
      pista.appendChild(d); return { d: d, w: Array.prototype.slice.call(d.children) };
    });
    marcos.push({ f: f, col: col, pista: pista, vs: vs, cur: -2 });
  });

  var t0 = performance.now(), pausado = false, lento = false, base = 0, ult = performance.now();
  function ahora() { return base; }
  function pinta() {
    var t = ahora() % VUELTA;
    marcos.forEach(function (m) {
      var cur = -1, i;
      for (i = 0; i < VERSOS.length; i++) if (VERSOS[i].x && VERSOS[i].t <= t) cur = i;
      if (cur >= 0 && t > fines[cur] + RESPIRO && !VERSOS[cur + 1].x) cur = cur; // el ultimo se queda
      if (cur !== m.cur) {
        m.cur = cur;
        m.vs.forEach(function (v, k) {
          v.d.classList.toggle("ahora", k === cur); v.d.classList.toggle("pasado", k < cur - 0 && k !== cur);
          if (k !== cur) v.w.forEach(function (w) { w.className = "w"; w.style.removeProperty("--p"); });
        });
        var ancla = m.col.clientHeight * 0.22;
        var dest = cur >= 0 ? m.vs[cur].d.offsetTop : -ancla * 0.4;
        m.pista.style.transform = "translateY(" + Math.round(ancla - dest) + "px)";
      }
      if (cur >= 0) {
        var ws = tiempos[cur];
        m.vs[cur].w.forEach(function (w, k) {
          var a = ws[k].a, b = ws[k].b, p = Math.max(0, Math.min(1, (t - a) / (b - a)));
          if (m.f === "A") { w.classList.toggle("dicha", t >= a); }
          else {
            w.style.setProperty("--p", (p * 100).toFixed(1));
            if (m.f === "C") w.classList.toggle("sonando", t >= a && t < b);
          }
        });
      }
    });
  }
  function bucle(n) {
    var dt = (n - ult) / 1000; ult = n;
    if (!pausado) base += dt * (lento ? 0.5 : 1);
    pinta(); requestAnimationFrame(bucle);
  }
  requestAnimationFrame(bucle);

  var b1 = document.getElementById("reinicia"), b2 = document.getElementById("pausa"), b3 = document.getElementById("lento");
  if (b1) b1.onclick = function () { base = 0; marcos.forEach(function (m) { m.cur = -2; }); };
  if (b2) b2.onclick = function () { pausado = !pausado; b2.setAttribute("aria-pressed", pausado ? "true" : "false"); };
  if (b3) b3.onclick = function () { lento = !lento; b3.setAttribute("aria-pressed", lento ? "true" : "false"); };
  window.addEventListener("resize", function () { marcos.forEach(function (m) { m.cur = -2; }); });
  // para las capturas de la prueba: ?t=SEGUNDOS congela la animacion en ese instante
  var q = /[?&]t=([0-9.]+)/.exec(location.search); if (q) { base = parseFloat(q[1]); pausado = true; }

  // el cuadro de tiempos: un verso, lo calculado contra lo que "dice" el cantante (inventado)
  var cont = document.getElementById("tiempos-cont");
  if (cont) {
    var verso = { t: 0, x: "cada nota que pasa se queda en la mesa" }, fin = 3.9, est = reparto(verso, fin);
    var desv = [0.00, 0.05, -0.10, 0.22, 0.30, 0.18, 0.00, -0.15, 0.05];   // lo que el cantante se adelanta o atrasa (inventado)
    var real = [], tt = 0;
    est.forEach(function (w, i) { var a = w.a + desv[i], b = w.b + (desv[i + 1] === undefined ? 0 : desv[i + 1]); real.push({ p: w.p, a: Math.max(0, a), b: Math.min(fin, Math.max(a + 0.12, b)) }); });
    function fila(nom, cl, arr, txt) {
      var h = '<div class="fila"><div class="nom">' + nom + '</div><div class="eje ' + cl + '">';
      arr.forEach(function (w, i) { h += '<div class="pal" style="left:' + (w.a / fin * 100) + '%;width:' + Math.max(1, (w.b - w.a) / fin * 100 - 0.4) + '%">' + (txt ? txt(w, i) : w.p) + '</div>'; });
      return h + '</div></div>';
    }
    cont.innerHTML = fila("Lo que calcula la rocola", "est", est) + fila("Lo que dice el cantante", "rea", real) +
      fila("Diferencia", "dif", est, function (w, i) { var d = real[i].a - w.a; return (d >= 0 ? "+" : "−") + Math.abs(d).toFixed(1).replace(".", ","); });
  }
})();
