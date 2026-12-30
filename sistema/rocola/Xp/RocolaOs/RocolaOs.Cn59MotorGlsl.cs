// LOS SOMBREADORES DEL CIELO NUEVO (port de la maqueta, S/cielos/cielo.src.js: FN nubes, FG rayos, FC todo junto, VE/FE estrellas), mas los de
// la pantalla (estirar y mezclar dos vueltas, el relampago y la luna con la textura que ya hornea el programa). La maqueta cuenta y desde abajo:
// en las imagenes de en medio igual; los que pintan en la pantalla (fila 0 arriba) dan la vuelta, y todos escriben B,G,R (como el programa).
namespace Rocola
{
    internal static class RocolaOsCnGlsl
    {
        private const string Ini = "#version 300 es\n";
        private const string Prec = "precision highp float;precision highp sampler3D;precision highp sampler2D;\n";
        internal const string VsImagen = Ini + "in vec2 p;out vec2 uv;void main(){uv=p*.5+.5;gl_Position=vec4(p,0,1);}\n";
        // los puntos, en pixeles de la pantalla (como los de XP, con el medio pixel)
        internal const string VsPantalla = Ini + "in vec2 p;uniform vec2 m;out vec2 uv;void main(){vec2 n=(p+.5)*m-1.;uv=vec2(n.x*.5+.5,.5-n.y*.5);gl_Position=vec4(n,0,1);}\n";
        private const string Corr = @"uniform vec4 uCv;uniform vec3 uDv;
// donde estaba ese rumbo en la imagen de nubes que se ve (su camara); rn, lo mismo contando lo que las llevo el viento desde entonces
vec2 cual(vec3 w){vec3 c=vec3(w.x,w.y*uCv.w-w.z*uCv.z,w.z*uCv.w+w.y*uCv.z);return c.xy/max(c.z,.05)/uCv.xy+.5;}
vec2 rn(vec3 v){v.xz+=uDv.xy*(max(v.y,0.)+.015)*uDv.z;return cual(v);}
";
        private const string Comun = Corr + @"in vec2 uv;out vec4 o;uniform vec4 uCam;uniform vec2 uCen;
vec3 mira(vec2 q){vec3 v=normalize(vec3((q-uCen)*uCam.xy,1.));return vec3(v.x,v.y*uCam.w+v.z*uCam.z,v.z*uCam.w-v.y*uCam.z);}
float hg(float c,float g){float g2=g*g;return(1.-g2)/pow(max(1e-4,1.+g2-2.*g*c),1.5);}
float hz(vec2 p){return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715))));}
float hb(vec2 p){vec3 q=fract(vec3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return fract((q.x+q.y)*q.z);}
";
        // (LA y LR: el primer paso hacia la luz y cuanto crece; con 3 pasos tienen que llegar tan lejos como con 4, si no la nube sale gris y sin panza)
        internal static string Fn(int pasos, int luces) { return Ini + Prec + "#define PASOS " + pasos + "\n#define LUCES " + luces + "\n#define LA " + (luces <= 3 ? ".08" : ".05") + "\n#define LR " + (luces <= 3 ? "2.3" : "1.95") + "\n" + Comun + @"
uniform sampler3D uF,uD;uniform sampler2D uM;uniform vec3 uSol,uLa;uniform vec4 uCl;uniform vec2 uVi;uniform float uJ,uMo,uAl,uTo;uniform sampler2D uN;
const float R0=6360.;
// (la 67) lo que no cambia en toda la nube, una vez: el mapa desde donde hay nube (MN), su cuesta y lo que ondula la panza. El paso sin nube en el mapa (casi todos
// con el cielo despejado) sale en 11 grupos y no en 27: ni mira a que altura va
// (la 69) la altura, solo donde el mapa dice que hay nube; y la muestra hacia la luz (dens) sin el detalle de cerca, que nunca le toca
float MN,KN,ON;
float densm(vec3 p,float h,float lej,vec4 m){float k=clamp((m.r-MN)/KN,0.,1.),y=(h-(m.b-.42)*ON)/mix(mix(.26,1.,k*k*.6+k*.4),1.,uCl.y),q=0.;
 if(y-y*y>0.){float cu=smoothstep(0.,.07,y)*pow(1.-y,.55),es=smoothstep(0.,.22,y)*smoothstep(1.,.55,y),pr=mix(cu,es,uCl.y);
 float s=texture(uF,vec3((p.xz+uVi*1.06)/4.6,p.y/2.3).xzy).r;float d=s-mix(1.02,mix(.30,.06,uCl.y),sqrt(k)*pr);if(d>0.){
 if(lej<1.){float e=texture(uD,(p+vec3(uVi.x*1.12,-uMo,uVi.y))/vec3(.82)).r;d-=(1.-lej)*mix(e,1.-e,clamp(y*2.6,0.,1.))*.24*(1.-.5*uCl.y);}
 q=clamp(d*3.4,0.,1.);}}return q;}
float dens(vec3 p,float h){vec4 m=textureLod(uM,(p.xz+uVi)/21.,2.);float a=m.r-MN,k=clamp(a/KN,0.,1.),y=(a>0.?(h-(m.b-.42)*ON):0.)/mix(mix(.26,1.,k*k*.6+k*.4),1.,uCl.y),q=0.;
 if(y-y*y>0.){float cu=smoothstep(0.,.07,y)*pow(1.-y,.55),es=smoothstep(0.,.22,y)*smoothstep(1.,.55,y),pr=mix(cu,es,uCl.y);
 float s=texture(uF,vec3((p.xz+uVi*1.06)/4.6,p.y/2.3).xzy).r;q=clamp((s-mix(1.02,mix(.30,.06,uCl.y),sqrt(k)*pr))*3.4,0.,1.);}
 return q;}
float alto(float r2,float s){return r2/(R0*s+sqrt(R0*R0*s*s+r2));}
void main(){vec3 v=mira(uv);if(v.y<.004){o=vec4(0);return;}
 float b=uCl.w,g=uCl.z,t0=alto(b*(b+2.*R0),v.y),t1=alto((b+g)*(b+g+2.*R0),v.y);float L=min(t1-t0,mix(9.,15.,uCl.y));if(t0>95.){o=vec4(0);return;}
 float c=dot(v,uSol),f0=mix(hg(c,.72),hg(c,-.18),.32),f1=mix(hg(c,.36),hg(c,-.09),.32),f2=hg(c,.12),st=L/float(PASOS),t=t0+st*fract(hb(gl_FragCoord.xy)+uJ),T=1.,S=0.,A=0.,B=0.,Z=0.;
 vec3 lu=uLa;MN=1.-uCl.x;KN=mix(.36,.5,uCl.y);ON=mix(.10,.34,uCl.y);
 // (la 67) con pocas nubes ninguna pasa de uTo del espesor (RocolaOsCnMotor.TopeNube): los pasos de mas arriba daban cero, y no se dan
 int nn=PASOS;if(uTo<1.){float ba=b+g*uTo;nn=min(PASOS,int(max(0.,alto(ba*(ba+2.*R0),v.y)-t)/st)+2);}
 for(int i=nn;;){if(i<=0)break;i--;vec3 p=v*t;float lj=clamp((t-14.)/26.,0.,1.);vec4 m=textureLod(uM,(p.xz+uVi)/21.,lj*2.);if(m.r>MN){float h=p.y+dot(p.xz,p.xz)/(2.*R0)-b,y=h/g,d=densm(vec3(p.x,h,p.z),y,lj,m);
  if(d>.002){float ta=0.,a=LA,q=0.;for(int j=0;j<LUCES;j++){float w=a*1.15;q+=w*.5;vec3 r=vec3(p.x,h,p.z)+lu*q;ta+=dens(r,r.y/g)*w;q+=w*.5;a*=LR;}
   ta*=26.;float E=f0*exp(-ta)+.55*f1*exp(-ta*.38)+.34*f2*exp(-ta*.13);float ex=d*26.*st,tr=exp(-ex),w=T*(1.-tr);
   S+=w*E*(1.-.55*exp(-d*9.)*(1.-smoothstep(.2,.95,c)));A+=w*mix(.30,1.,smoothstep(-.05,.8,y))*mix(1.12,.55,d);B+=w*(1.-smoothstep(0.,.35,y));Z+=w*t;T*=tr;if(T<.012){T=0.;break;}}}
  t+=st;}
 float al=1.-T,le=exp(-max(0.,t0-26.)/34.);float ia=1./max(al,1e-4);o=vec4(sqrt(clamp(S*ia/6.,0.,1.)),sqrt(clamp(A*ia,0.,1.)),sqrt(clamp(B*ia,0.,1.)),1.)*al*le;
 // el promedio con la imagen anterior, corrida: cada punto de la nube, donde estaba entonces (lo que no salia en ella, solo lo nuevo)
 vec3 w=v*(al>.02?Z*ia:t0+.25*L);w.xz+=uDv.xy;vec2 q=cual(w);vec2 fu=step(abs(q-.5),vec2(.5));o=mix(texture(uN,q),o,mix(1.,uAl,fu.x*fu.y));}
"; }
        internal static string Fg() { return Ini + Prec + Comun + @"uniform sampler2D uN;uniform vec2 uAs;void main(){vec2 du=rn(mira(uv))-uv,d=(uAs-uv)/20.,q=uv+du+d*hz(gl_FragCoord.xy);float s=0.,w=1.;for(int i=0;i<20;i++){float en=step(0.,q.x)*step(q.x,1.)*step(q.y,1.);s+=w*mix(.6,1.-texture(uN,q).a,en);w*=.955;q+=d;}o=vec4(vec3(s/13.4),1.);}
"; }
        // NOCHE (Via Lactea, gas, luna, azul), SOL (sol y cirros), AGUA (abajo del horizonte): las variantes que no hacen falta no se calculan.
        // CERRADA (va con NOCHE y SOL): el sol a mas de 18 grados bajo la raya. Todo lo suyo vale cero justo (su boveda, su luz, su resplandor y el aire
        // que alumbra; RocolaOsCnMotor.Cerrada lo comprueba): no se calcula. Los puntos salen iguales, uno por uno
        internal static string Fc(bool noche, bool sol, bool agua, bool cerrada = false)
        {
            return Ini + Prec + (noche ? "#define NOCHE\n" : "") + (sol ? "#define SOL\n" : "") + (agua ? "#define AGUA\n" : "") + (cerrada ? "#define CERRADA\n" : "") + Comun + @"
uniform sampler2D uA,uB,uC,uE,uN,uGr,uM,uRz,uVL;uniform vec3 uSol,uLun,uTS,uTL,uCS,uCL,uAz,uAh,uAc;uniform vec4 uEx,uW,uRa;uniform mat3 uEq;uniform vec4 uMu[3];uniform vec4 uNa,uNb;uniform vec2 uAs,uAl,uVi,uCm;uniform vec4 uFa;uniform float uT,uHo,uAsp;uniform vec4 uCq;
#ifdef CERRADA
#define LUZ(sol,luna) luna
#else
#define LUZ(sol,luna) (uSol.y>-.06?sol:luna)
#endif
vec3 tm(vec3 x){x*=uEx.x;x=x*(2.51*x+.03)/(x*(2.43*x+.59)+.14);x=clamp(x,0.,1.);x=pow(x,vec3(1./2.2));float g=dot(x,vec3(.3,.55,.15));return clamp(mix(vec3(g),x,1.16),0.,1.);}
vec3 bov(sampler2D a,sampler2D b,vec3 v,vec3 s,float mi){float c=dot(normalize(v.xz+1e-5),normalize(s.xz+1e-5));vec2 q=vec2(acos(clamp(c,-1.,1.))/3.14159,sqrt(asin(clamp(v.y,0.,1.))/1.5708));q=(q*35.+.5)/36.;return texture(a,q).rgb+texture(b,q).rgb*hg(dot(v,s),.78)*.0796*mi;}
void main(){vec2 U=uv;float ag=uHo-uv.y;
#ifdef AGUA
 if(ag>0.){float on=texture(uM,vec2(uv.x*1.7+uT*.004,.7/(ag+.05)*.16+uT*.018)).b+texture(uM,vec2(uv.x*.8-uT*.006,1.4/(ag+.05)*.16-uT*.022)).b-1.;U=vec2(uv.x+on*ag*.34,uHo+ag*(1.05+on*.5)+.004);}
#endif
 vec3 v=mira(U);float su=v.y,el=max(v.y,0.);v.y=max(v.y,.0005);v=normalize(v);vec2 a1=vec2(uAsp,1.);
 float alto=smoothstep(.22,.48,uSol.y)*(1.-uW.w),dsol=length((U-uAs)*a1);
#ifdef CERRADA
 vec3 L=vec3(0.);
#else
 vec3 L=bov(uA,uB,v,uSol,1.-.62*alto*exp(-dsol*dsol*5.));
#endif
#ifdef NOCHE
 if(uEx.z>0.)L+=bov(uC,uE,v,uLun,1.)*uEx.z;
#endif
 float gr=texture(uGr,U).r;vec2 pn=.6/vec2(textureSize(uN,0)),un=rn(v);
 // LAS NUBES CON CUERPO (C1, C2, C3): el ruido del mapa, pegado al plano de las nubes (se mueve con ellas), deshace la orilla y les da relieve. De cerca (arriba) mas
 vec2 pc=v.xz*.55/(v.y+.55)+uVi*.17,ce=smoothstep(vec2(.03,.10),vec2(.30,.55),vec2(v.y)),ha=normalize(LUZ(uSol,uLun).xz+1e-4);
 // (uRz: r y b, los del mapa; g y a, los mismos con las cuestas limitadas. Corren la nube sin que se doble: ni bolitas ni hoyos)
 vec3 g1=texture(uM,pc*2.2).rgb;vec4 g2=texture(uRz,pc.yx*6.+.37);float bu=g1.r-texture(uM,pc*2.2+ha*.03).r;
 vec2 de=(vec2(g1.r,g2.a)-.5)*(.007+.018*ce.y)+(vec2(g2.g,g1.b)-.5)*(.006+.012*ce.y);un+=de*ce.x;
 vec4 n=.5*(texture(uN,un+pn*vec2(.7,.5))+texture(uN,un-pn*vec2(.7,.5)));
 float grano=mix(g1.r*.30+g2.b*.40+g2.r*.30-.45,g1.r*.55+g1.b*.35+g2.b*.20-.52,uW.w),nk=smoothstep(.35,.9,uEx.y)*(1.-uW.w);
 // la orilla se deshace con el ruido (el centro, lleno, se queda entero); de noche, pocas y delgadas
 float na2=clamp(n.a*1.04,0.,1.);na2=clamp(na2+grano*2.2*na2*(1.-na2)*ce.x,0.,1.);
 na2*=mix(1.,.80*smoothstep(.28,.62,g1.b+.25*n.a)*smoothstep(.0,.16,v.y),nk);
 na2=mix(na2,max(na2,.95),smoothstep(.75,.97,uW.w)*(1.-nk));
 float cx=0.,sd=0.,es=0.,ds=length((U-uAs)*a1);
#ifdef SOL
#ifndef CERRADA
 float hal=exp(-ds*ds*150.)*.55+exp(-ds*8.)*.22+.008/(ds*ds*60.+.05);vec3 so=uTS*hal*mix(.25,1.4,gr*gr);
 L+=so*.10*step(-.2,uAs.y)*uCq.x*(1.-.6*alto);
#endif
 float dc=9./(v.y+.055);vec2 ci=v.xz*dc;vec4 mc=texture(uM,(ci+uVi*.6)/62.),md=texture(uM,(ci.yx+uVi*.4)/23.);cx=clamp(mc.g*1.5*(.55+.9*md.b)-(1.-uW.x)*.55,0.,1.)*smoothstep(.02,.16,v.y);
#ifdef CERRADA
 if(uCL.g>0.){vec3 Lc=uCL*mix(hg(dot(v,uLun),.6),1.,.5)*.25;L=mix(L,Lc,cx*.72);}
#else
 float cs=dot(v,uSol),fc=mix(hg(cs,.6),1.,.55);vec3 Lc=uCS*fc*.30+uAz*.75+uCL*mix(hg(dot(v,uLun),.6),1.,.5)*.25;L=mix(L,Lc,cx*.72);
#endif
#endif
#ifdef CERRADA
 vec3 c=vec3(0.);if(uEx.z>0.||uCL.g>0.){L=mix(L,vec3(dot(L,vec3(.25,.6,.15)))*vec3(.97,1.,1.06),.62*uW.w);c=tm(L*(1.-.60*uW.w));}
#else
 L=mix(L,vec3(dot(L,vec3(.25,.6,.15)))*vec3(.97,1.,1.06),.62*uW.w);vec3 c=tm(L*(1.-.60*uW.w));
#endif
 float nf=uEx.y;vec3 na=mix(vec3(.105,.20,.40),mix(vec3(.040,.088,.225),vec3(.014,.030,.105),smoothstep(.25,.95,v.y)),smoothstep(0.,.42,v.y));c=1.-(1.-c)*(1.-na*nf*(1.-.35*uW.w));
#ifdef NOCHE
 vec3 e=uEq*v;vec2 q=vec2(.5-atan(e.y,e.x)/6.28318,asin(clamp(e.z,-1.,1.))/3.14159+.5);vec3 vl=textureLod(uVL,vec2(fract(q.x),1.-q.y),0.).rgb;vl=pow(vl,vec3(1.25))*vec3(.95,.92,1.15);float ex=smoothstep(.02,.34,v.y)*(1.-cx*.8)*uFa.w*(1.-.3*uFa.z)*uCq.z;c=1.-(1.-c)*(1.-vl*nf*ex*1.25);
 if(uNa.a+uNb.a>0.){float fb=textureLod(uM,uv*vec2(.62,.50)+uT*vec2(.0011,.0004),0.).b*.62+textureLod(uM,uv*vec2(1.5,1.25)-uT*vec2(.0008,.0011),0.).b*.38,hu=smoothstep(.30,.78,fb),la=dot(vl,vec3(.3,.5,.2));
  float fr=smoothstep(.05,.42,la)*(.35+1.0*hu);vec2 p1=(uv-vec2(.20,.70))*vec2(1.5,1.9),p2=(uv-vec2(.60,.82))*vec2(1.3,2.2),p3=(uv-vec2(.90,.60))*vec2(1.7,1.8);float nu=(exp(-dot(p1,p1)*7.)+exp(-dot(p2,p2)*6.)*.9+exp(-dot(p3,p3)*8.))*hu*hu*1.35;
  float qn=nf*smoothstep(.0,.30,v.y)*(1.-.8*uW.w);c=1.-(1.-c)*(1.-clamp(uNa.rgb*fr*uNa.a*qn*.46*(1.-.55*uFa.z*exp(-dot((uv-uAl)*a1,(uv-uAl)*a1)*22.)),0.,.55))*(1.-clamp(uNb.rgb*nu*uNb.a*qn*.50,0.,.6));
  float su3=exp(-el*7.)*.38*min(1.,uNa.a);float lc=dot(c,vec3(.3,.55,.15));c=mix(c,clamp(uNa.rgb*(.25+lc*1.15),0.,1.),su3*(1.-.35*uAc.b*(1.-nf)));}
#endif
 vec3 aire=c;
#ifdef NOCHE
 if(uFa.z>0.){vec2 w=(U-uAl)*a1/.052;float r=length(w);float hl=(exp(-r*r*.10)*.34+exp(-r*.55)*.26)*mix(1.,.34,nf);c=1.-(1.-c)*(1.-uTL*hl*uCq.x*uFa.z*(1.-.6*uW.w)*mix(.5,1.,gr));}
#endif
#if defined(SOL)&&!defined(CERRADA)
 float dd=ds/.031;sd=smoothstep(1.10,.78,dd)*step(-.1,uSol.y+.12)*smoothstep(-.02,.0,su)*(1.-cx*.5)*(1.-uW.w);vec3 cd=pow(max(uTS,0.)/max(.001,max(uTS.r,max(uTS.g,uTS.b))),vec3(.55));cd=mix(cd,vec3(1.,.98,.86),alto);es=alto*smoothstep(-.02,.0,su)*(1.-cx*.6)*mix(uCq.x,1.,.65*(1.-nf));c=1.-(1.-c)*(1.-vec3(1.,.76,.38)*(exp(-ds*ds*140.)*.48+exp(-ds*ds*30.)*.16)*es);c=1.-(1.-c)*(1.-min(vec3(1.),cd*1.25)*(smoothstep(1.10,.78,dd)*mix(uCq.y,1.,.65*(1.-nf))+.55*exp(-dd*dd*.55)*uCq.x)*step(-.1,uSol.y+.12)*smoothstep(-.02,.0,su)*(1.-cx*.5)*(1.-uW.w));
#elif defined(CERRADA)
 c=1.-(1.-c)*(1.-uTS);
#endif
 // (la 60) LA LUZ DE LA NUBE, solo en los puntos que la llevan (despejado, uno de cada cinco): con na2 = 0, abajo queda c*1+cn*0, el mismo numero. La luna
 // en nublado (uCm.y) pone nube donde no la hay: entonces, en todos. Lo que se lee de uM va fuera: elige su tamano con los puntos de al lado
 // nublado: sin parches blancos sueltos (la luz directa apretada); de noche con pocas nubes, sin anillos (la luz pareja, sin cerco claro)
#define COLOR n.rgb/=max(n.a,.004);n.rgb*=n.rgb;n.r*=6.;float hu=smoothstep(.75,.97,uW.w)*(1.-nk)*(1.-smoothstep(.2,.85,n.a));n.r=mix(n.r,.20,hu);n.g=mix(n.g,.6,hu);n.b=mix(n.b,.3,hu);n.r=mix(n.r,.10+.55*n.r/(1.+2.*n.r),uW.w);n.r=mix(n.r,.16,nk*.75);n.g=mix(n.g,.62,nk*.55);
#if defined(SOL)&&!defined(CERRADA)
 COLOR   // (lo usa tambien el resplandor del final)
#endif
#ifndef CERRADA
 float m1=texture(uM,pc*.46+.19).b,m2=texture(uM,v.xz/(v.y+.06)*.11).b;
#endif
#ifdef SOL
 if(na2>0.||uCm.x*uCm.y>0.)
#endif
 {
#if !defined(SOL)||defined(CERRADA)
 COLOR
#endif
 // la cara al sol (o a la luna): donde hacia alla hay menos nube, le pega la luz; donde hay mas, sombra
 vec2 al=LUZ(uAs,uAl)-U;float lado=n.a-texture(uN,un+normalize(al+1e-4)*(.010+.018*ce.y)).a;
 float dn=1.6/(v.y+.03),ai=1.-exp(-dn*.017*(1.+uW.z*.6));vec3 mu=vec3(0);for(int i=0;i<3;i++){float k=(U.x-uMu[i].w)*3.2;mu+=uMu[i].rgb*exp(-k*k);}
#ifdef CERRADA
 vec3 cn=vec3(0.);if(uCL.g>0.)cn=tm(uCL*n.r*.62*(1.-.10*uCq.w));
#else
 vec3 Ln=(uCS+uCL)*n.r*.62*(1.-.10*uCq.w)+uAz*n.g*1.02+uAh*n.b*(.07+.30*pow(.5+.5*dot(normalize(v.xz+1e-5),normalize(uSol.xz+1e-5)),3.))*(.5+m2);
 vec3 cn=tm(Ln);
#endif
 cn=1.-(1.-cn)*(1.-(na*1.25+vec3(.03,.035,.05))*nf*(.55+.45*n.g));cn+=mu*(n.b*.55+n.g*.10)*uRa.x*smoothstep(.55,.0,v.y)*mix(1.,.62,nf);
 cn*=mix(1.,.45+1.25*n.g*n.g,nf*uW.w);cn+=vec3(.035,.05,.095)*nf*uW.w*smoothstep(.15,.85,n.b);
 // el relieve: grano por dentro, luz de un lado y sombra del otro (el tope de bu: sin puntos blancos sueltos)
#ifdef CERRADA
 cn*=1.+grano*(.30-.10*uW.w)*(.4+.6*ce.y)+(clamp(lado,-.45,.35)*(.40-.18*uW.w)+min(bu,.05)*(.55-.3*uW.w)*(.3+.7*ce.y))*(1.-.6*nk);
#else
 // nublado de dia: por zonas grandes que van con las nubes, mas o menos relieve y algo mas claro u oscuro (parejo parecia un acolchado). De noche o despejado, nada
 float nd=uW.w*(1.-uEx.y),ma=clamp(m1*2.5-.75,0.,1.);cn*=1.+nd*(ma*.24-.108);
 cn*=1.+(1.+nd*(ma*1.15-.75))*(grano*(.30-.10*uW.w)*(.4+.6*ce.y)+(clamp(lado,-.45,.35)*(.40-.18*uW.w)+min(bu,.05)*(.55-.3*uW.w)*(.3+.7*ce.y))*(1.-.6*nk));
#endif
 cn+=uTL*max(lado,0.)*.10*nk*uCq.x;
 cn=mix(cn,aire,clamp(ai,0.,.92));
#ifdef NOCHE
 // cerca de la luna: con pocas nubes se vuelven claras y delgadas; con nublado queda su resplandor detras
 if(uCm.x>0.){float dl=length((U-uAl)*a1)/uCm.x,cer=(1.-smoothstep(1.1,2.3,dl))*(1.-uCm.y)*nf;cn+=vec3(.17,.20,.29)*cer*uCq.x;na2*=1.-.55*cer;cn+=uTL*exp(-dl*dl*.16)*.30*uCm.y*nf*uCq.x;na2=mix(na2,max(na2,.93),uCm.y*nf*exp(-dl*dl*.07));}
#endif
 c=c*(1.-na2)+cn*na2;}
 sd*=1.-na2;
#if defined(SOL)&&!defined(CERRADA)
 c=1.-(1.-c)*(1.-tm(uTS*(exp(-ds*7.)*.07+exp(-ds*ds*260.)*.22)*mix(.2,1.,gr)*(1.-.8*uW.w))*step(-.1,uSol.y+.10)*.55*uCq.x);
 c=mix(c,min(vec3(1.),c*vec3(1.16,1.04,.80)),exp(-ds*ds*30.)*es*(1.-.8*na2)*(1.-.6*smoothstep(1.2,.8,ds/.031)));
 // nublado: del sol solo queda un resplandor suave detras del manto
 c=1.-(1.-c)*(1.-vec3(.92,.89,.80)*(exp(-ds*ds*16.)*.20+exp(-ds*ds*90.)*.12)*uW.w*smoothstep(.02,.22,uSol.y)*(.7+.6*(1.-n.b))*uCq.x);
#elif defined(CERRADA)
 c=1.-(1.-c)*(1.-uTS);   // (uTS vale cero: el mismo redondeo que arriba, para que ni un punto cambie)
#endif
 if(uAc.g>0.||uW.y>0.){   // (la 60) sin lluvia ni bruma, c se queda igual
 float co=uAc.g*smoothstep(.34,.0,v.y)*(.55+.45*texture(uM,vec2(U.x*.9+uT*.004,U.x*.15+U.y*.06)).b);
#ifdef CERRADA
 vec3 gn=mix(vec3(0.),na,nf*.8);
#else
 vec3 gn=mix(tm(uAh*1.1),na,nf*.8);
#endif
 c=mix(c,gn*.82,co*.7);
 float nb=uW.y*exp(-v.y*mix(9.,1.5,uW.y))*(.72+.5*texture(uM,vec2(U.x*.55+uT*.006,U.y*.7-uT*.002)).b);c=mix(c,mix(gn*1.06,vec3(.62,.66,.72)*(1.-nf*.78)*uAc.b,.45),clamp(nb,0.,.93));
 }
 c+=vec3(.95,.52,.20)*.085*nf*exp(-el*13.)*(1.+uW.w);
 if(ag>0.&&uFa.y<0.)c*=mix(1.,.45,clamp(ag*9.,0.,1.));else if(ag>0.){c*=mix(vec3(1.),mix(.82,.62,smoothstep(0.,.16,ag))*vec3(.92,.98,1.05),smoothstep(0.,.03,ag));vec3 son=uNa.rgb*min(uNa.a,1.)*.6+uNb.rgb*min(uNb.a,1.)*.4;c=1.-(1.-c)*(1.-son*.24*smoothstep(0.,.07,ag));}

 // de noche, azul hondo y con contraste: lo gris de la luna y la bruma no debe tapar las estrellas; los colores de la cancion se respetan
 float gris=1.-smoothstep(.06,.24,max(c.r,max(c.g,c.b))-min(c.r,min(c.g,c.b)));gris*=max(1.-smoothstep(.30,.62,dot(c,vec3(.3,.55,.15))),smoothstep(0.,.35,na2));c=mix(c,c*vec3(.56,.68,.98),nf*gris*(1.-.6*uW.w)*.85);c=mix(c,c*c*(3.-2.*c),nf*.30*(1.-uW.w));
 c*=1.-uEx.w*mix(.55,1.,smoothstep(.1,.9,uv.y));
 // de dia, mientras alguien elige, todo el fondo mas tenue (nubes igual que el cielo); el disco del sol baja menos: ya lo baja su cuerpo
 c*=1.-.25*uCq.w*(1.-nf)*(1.-.6*sd);
 // una sombra suave de dia detras de las letras sin vidrio: la ficha de la atraccion (uAc.r > 0) o el renglon de arriba de la pared (uAc.r < 0)
 if(uAc.r!=0.){vec2 ls=(uv-vec2(.64,.57))*vec2(3.3,4.2);c*=1.-max(uAc.r,0.)*.34*exp(-dot(ls,ls)*dot(ls,ls))-max(-uAc.r,0.)*.40*smoothstep(.85,.96,uv.y);}
#if defined(SOL)&&!defined(CERRADA)
 // el disco del sol, al final: las bajas del fondo (la pared, mientras alguien elige) no lo dejan gris. Crema a toda hora: sin el tope de azul y el poco
 // de verde, a media manana y a media tarde (con el fondo casi blanco) solo le subia el rojo y salia ROSA
 c=mix(c,max(min(c*vec3(1.,1.035,1.),vec3(1.,1.,.81)),cd*vec3(1.,.95,.78)),sd*(1.-nf));
#endif
 c+=(hz(gl_FragCoord.xy)-.5)/255.;o=vec4(c,0.);}
";
        }
        internal static readonly string VsEstrellas = Ini + Prec + Corr + @"in vec4 e;uniform mat3 uIn;uniform vec4 uCam;uniform vec2 uCen;uniform sampler2D uN;uniform vec4 uS,uAl,uTx;uniform float uTop,uKx,uTa;out vec4 co;
void main(){vec3 v=uIn*vec3(cos(e.y)*cos(e.x),cos(e.y)*sin(e.x),sin(e.y));vec3 c=vec3(v.x,v.y*uCam.w-v.z*uCam.z,v.z*uCam.w+v.y*uCam.z);if(v.y<.01||c.z<.05){gl_Position=vec4(9,9,9,1);gl_PointSize=1.;co=vec4(0);return;}
 vec2 q=c.xy/c.z/uCam.xy+uCen;float m=e.z,br=pow(10.,-.4*(m-4.1)*.60);float h=fract(sin(dot(e.xy,vec2(127.1,311.7)))*43758.5),ti=1.-(.42-.22*v.y)*pow(.5+.5*sin(uS.x*(2.1+5.*h)+h*40.),2.)*step(m,6.4);
 float tr=(1.-textureLod(uN,rn(v),0.).a)*(1.-.95*smoothstep(.75,.97,uTa));float d=length((q-uAl.xy)*vec2(uAl.w,1.));br*=ti*tr*uS.y*smoothstep(.0,.30,v.y)*smoothstep(uAl.z*1.0,uAl.z*2.6,d);if(m<4.5)br*=1.-uTop*.96*(1.-smoothstep(.12,.17,1.-q.y));
 // detras de los letreros de la atraccion (uTx: su caja, y desde arriba)
 vec2 fu=max(uTx.xy-q,q-uTx.zw);br*=1.-uKx*(m<5.6?.86:.5)*(1.-smoothstep(0.,.04,max(fu.x,fu.y)));
 vec3 k=mix(vec3(.62,.74,1.),vec3(1.,.97,.93),smoothstep(-.2,.55,e.w));k=mix(k,vec3(1.,.74,.48),smoothstep(.6,1.7,e.w));
 k=clamp(mix(vec3(dot(k,vec3(.333))),k,1.35),0.,1.);float h3=fract(h*91.7);br*=mix(1.,.45+1.9*h3*h3*h3,smoothstep(5.2,6.8,m));
 float s=clamp(1.8+2.5*sqrt(br),1.8,21.)*uS.z;gl_PointSize=s;co=vec4(k*min(1.25,.36*br+.95*sqrt(br)),br);
 if(br<.004){gl_Position=vec4(9,9,9,1);return;}gl_Position=vec4(q.x*2.-1.,1.-q.y*2.,0,1);}
";
        internal const string FsEstrellas = Ini + "precision mediump float;in vec4 co;uniform float uCf;out vec4 o;void main(){vec2 p=gl_PointCoord*2.-1.;float r=dot(p,p);if(r>1.)discard;float g=exp(-r*(co.a>1.?9.:3.4))+(co.a>1.1?.16*(exp(-abs(p.x)*4.-abs(p.y)*26.)+exp(-abs(p.y)*4.-abs(p.x)*26.)):0.)*1.6;o=vec4(min(co.bgr*g*(1.-r),vec3(1.))*uCf,0.);}\n";
        // LAS GRANDES (graves) Y LAS MEDIANAS (voz y agudos). uS: tiempo, brillo, escala, renglon de abajo; uMs: graves, agudos, corte de grandes y de medianas
        internal static readonly string VsGrandes = Ini + Prec + Corr + @"in vec4 e;uniform mat3 uIn;uniform vec4 uCam;uniform vec2 uCen;uniform sampler2D uN;uniform vec4 uS,uAl,uMs,uGe,uPo,uTx;uniform float uTop,uKx,uTa;out vec4 co;out float fo;
void main(){co=vec4(0);fo=0.;float m=e.z;float gr=1.-smoothstep(uMs.z-.2,uMs.z+.2,m),me=(1.-smoothstep(uMs.w-.2,uMs.w+.2,m))*(1.-gr);
 vec3 v=uIn*vec3(cos(e.y)*cos(e.x),cos(e.y)*sin(e.x),sin(e.y));vec3 c=vec3(v.x,v.y*uCam.w-v.z*uCam.z,v.z*uCam.w+v.y*uCam.z);
 if(gr+me<.01||(e.x>6.2832&&e.x<=12.566)||v.y<.03||c.z<.05){gl_Position=vec4(9,9,9,1);gl_PointSize=1.;return;}
 vec2 q=c.xy/c.z/uCam.xy+uCen;float h=fract(sin(dot(e.xy,vec2(127.1,311.7)))*43758.5),h2=fract(h*57.31),ju=e.x>12.566?.55:1.;
 float tr=(1.-textureLod(uN,rn(v),0.).a)*(1.-.95*smoothstep(.75,.97,uTa)),d=length((q-uAl.xy)*vec2(uAl.w,1.)),sp=.80+.75*clamp((3.3-m)/4.2,0.,1.),gp=uMs.x*(.6+.4*h2),ch=uMs.y*pow(.5+.5*sin(uS.x*(4.+5.*h)+h*60.),5.);
 float vi=tr*min(1.25,uS.y)*smoothstep(.03,.16,v.y)*smoothstep(uAl.z*1.0,uAl.z*1.9,d)*(.80+.20*sin(uS.x*(.9+1.9*h2)+h*40.));
 float tp=uTop*(1.-smoothstep(.12,.17,1.-q.y));vi*=1.-.9*tp;
 vec2 fu=max(uTx.xy-q,q-uTx.zw);float le=uKx*(1.-smoothstep(0.,.05,max(fu.x,fu.y)));vi*=1.-.9*le;
 if(uS.w>=0.)vi*=mix(.3,1.,smoothstep(uS.w-.02,uS.w+.035,q.y));
 float ta=1.-.22*smoothstep(2.8,3.3,m)*(1.-min(1.,gp*1.4));
 float s=ju*(gr*(62.+26.*h2)*sp*(1.22+.46*gp)*ta+me*(22.+12.*h2)*(1.+.80*ch))*uS.z;s*=(1.-.55*tp)*(1.-.5*le);gl_PointSize=min(s,255.);
 vec3 k=mix(vec3(.62,.74,1.),vec3(1.,.97,.93),smoothstep(-.2,.55,e.w));k=mix(k,vec3(1.,.74,.48),smoothstep(.6,1.7,e.w));
 vec3 kt=mix(k,h2<.5?uGe.rgb:uPo.rgb,uGe.w*step(fract(h2*13.7),.55)*.62);co=vec4(kt*vi*(gr*(.94+.46*gp)+me*(.66+1.0*ch)),1.);fo=gr;
 gl_Position=vec4(q.x*2.-1.,1.-q.y*2.,0,1);}
";
        internal const string FsGrandes = Ini + "precision mediump float;in vec4 co;in float fo;uniform float uCf;out vec4 o;void main(){vec2 p=gl_PointCoord*2.-1.;float r=dot(p,p);if(r>1.)discard;vec2 a=abs(p);if(r>.42&&min(a.x,a.y)>.12)discard;float nu=exp(-r*mix(44.,150.,fo)),fi=mix(26.,62.,fo),cz=exp(-a.x*4.2-a.y*fi*(1.+a.x*1.6))+exp(-a.y*4.2-a.x*fi*(1.+a.y*1.6)),ha=exp(-r*13.),b=1.-r;vec3 c=(co.rgb*(ha*.30+cz)+mix(co.rgb,vec3(dot(co.rgb,vec3(.34))),.55)*nu*2.1)*b*b;o=vec4(min(c.bgr,vec3(1.))*uCf,0.);}\n";
        // la pantalla: la vuelta de antes y la nueva, segun lo que va
        internal const string FsEstira = Ini + "precision highp float;precision highp sampler2D;in vec2 uv;out vec4 o;uniform sampler2D uP,uQ;uniform float uK,uBase;uniform vec2 uDy;\nvec3 co(sampler2D t,float y){float e=max(-y,y-1.);if(e<=0.)return texture(t,vec2(uv.x,y)).rgb;y=clamp(y,.002,.998);float w=min(e*8.,.25);vec3 s=vec3(0);for(int i=-4;i<=4;i++)s+=texture(t,vec2(uv.x+float(i)*.25*w,y)).rgb*(5.-abs(float(i)));return s/25.;}\nvoid main(){vec3 c=mix(co(uP,uv.y-uDy.x),co(uQ,uv.y-uDy.y),uK);float ab=1.-smoothstep(uBase-.02,uBase+.035,uv.y);c*=mix(1.,min(1.,.17/max(dot(c,vec3(.3,.55,.15)),.001)),ab);c+=(fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715))))-.5)/255.;o=vec4(c.bgr,1.);}\n";
        // lo mismo donde no se asoma una orilla (0 <= y <= 1 en las dos vueltas): sin letras sin vidrio debajo, 8 instrucciones por punto; con ellas
        // (la 60, FsEstiraLetras), 15 y sin saltos; el completo, 25 y dos saltos. Los mismos puntos, uno por uno. (la 69) El cielo se guarda con alfa CERO (el
        // final de Fc, Degradado e Imagen) y aqui se suma (a.a): no cambia nada, pero asi el compilador de la Radeon junta las cuentas y ahorra 2 y 5
        internal const string FsEstiraSola = Ini + "precision highp float;precision highp sampler2D;in vec2 uv;out vec4 o;uniform sampler2D uP,uQ;uniform float uK;uniform vec2 uDy;\nvoid main(){vec4 a=texture(uP,vec2(uv.x,uv.y-uDy.x)),b=texture(uQ,vec2(uv.x,uv.y-uDy.y));vec3 c=mix(a.rgb,b.rgb,uK);c+=(fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715)))+a.a)-.5)/255.;o=vec4(c.bgr,1.);}\n";
        internal const string FsEstiraLetras = Ini + "precision highp float;precision highp sampler2D;in vec2 uv;out vec4 o;uniform sampler2D uP,uQ;uniform float uK,uBase;uniform vec2 uDy;\nvoid main(){vec4 a=texture(uP,vec2(uv.x,uv.y-uDy.x)),b=texture(uQ,vec2(uv.x,uv.y-uDy.y));vec3 c=mix(a.rgb,b.rgb,uK);float ab=1.-smoothstep(uBase-.02+a.a,uBase+.035,uv.y);c*=mix(1.,min(1.,.17/max(dot(c,vec3(.3,.55,.15)),.001)),ab);c+=(fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715)))+a.a)-.5)/255.;o=vec4(c.bgr,1.);}\n";
        // el relampago, sobre lo ya pintado (suma): alumbra la nube por dentro
        internal const string FsRayo = Ini + "precision highp float;precision highp sampler2D;in vec2 uv;out vec4 o;uniform sampler2D uN;uniform vec4 uR;\nvoid main(){vec4 n=texture(uN,(uv-.5)/1.08+.5);float g=n.g/max(n.a,.004);g*=g;vec2 d=(uv-uR.yz)*vec2(uR.w,1.);float ra=exp(-dot(d,d)*9.)*(.25+1.1*g)+.10;vec3 c=vec3(.66,.74,1.)*ra*uR.x*n.a+vec3(.30,.36,.62)*uR.x*.16;o=vec4(c.bgr,0.);}\n";
        // la luna: la textura que ya hornea el programa (fase, relieve, lunas especiales); de dia se suma, de noche casi tapa; la nube la tapa
        internal const string FsLuna = Ini + Prec + Comun + "uniform sampler2D uLT,uN;uniform vec4 uL,uK;uniform vec3 uTint;uniform vec2 uCm;\nvoid main(){vec2 w=(uv-uL.xy)*vec2(uL.w,1.)/uL.z;float r=length(w);if(r>1.02)discard;vec4 x=texture(uLT,vec2(w.x*.5+.5,.5-w.y*.5)*uK.zw);vec3 col=x.bgr*uTint*1.06;col=min(col,vec3(.72)+(col-.72)*.45);float n=clamp(texture(uN,rn(mira(uv))).a*1.04,0.,1.)*(1.-uCm.y);col=col*(1.-n*vec3(.30,.26,.16))+vec3(.30,.34,.44)*n*(1.-n)*.45;float cov=x.a*smoothstep(1.02,.975,r)*uK.x*(1.-.22*n)*(1.-uCm.y);o=vec4((col*cov).bgr,cov*mix(.20,.96,uK.y));}\n";
    }
}
