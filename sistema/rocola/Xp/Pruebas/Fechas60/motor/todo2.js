// todo2: lo mismo que todo1, para lo que una fecha NO dice: sin orilla de arriba en la barra (el suelo sale en todas las pantallas), sin colores en la barra de la
// cancion, la cabeza y el gorro con sus valores de fabrica, sin vuela ni arriba.
DECO.fecha('todo2',{nombre:'Todo 2',dias:'Pruebas',aurora:['1,2,3'],viste:{arriba:{img:'nievecap',alto:20,sube:0,en:{lista:1}},esquina:{img:'escarcha',tam:50,en:{barra:1,marco:1}}},gorro:{img:'gorro'},cabeza:{img:'trineo'},
 abajo(D){D.suelo('nieve',{n:3,sobra:0,alto:.6,baja:9,al:.5});D.suelo('nieve');D.fila([['casa',300,90,{pared:1}]])}});
