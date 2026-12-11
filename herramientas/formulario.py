"""Genera el formulario de opiniones como un solo archivo HTML, sin internet."""
import base64, io, os
from PIL import Image

R = "D:/TekkenUnivalle/Assets/Interfaz/"


def foto(nombre, w, h):
    im = Image.open(R + nombre).convert("RGBA")
    k = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    x, y = (im.width - w) // 2, (im.height - h) // 2
    im = im.crop((x, y, x + w, y + h))
    fondo = Image.new("RGB", im.size, (110, 12, 36))
    fondo.paste(im, mask=im)
    b = io.BytesIO()
    fondo.save(b, "JPEG", quality=86)
    return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()


def logo():
    im = Image.open(R + "logo_redondo.png").convert("RGBA")
    im.thumbnail((180, 180))
    b = io.BytesIO()
    im.save(b, "PNG")
    return "data:image/png;base64," + base64.b64encode(b.getvalue()).decode()


def tarjetas(campo, lista, w, h):
    return "\n".join(
        f'<label class="card"><input type="radio" name="{campo}" value="{n}"><img src="{foto(a, w, h)}" alt="" width="{w}" height="{h}"><span>{n}</span></label>'
        for n, a in lista)


PELEADORES = tarjetas("peleador", [("Erick", "erick_retrato.png"), ("German Rico", "german_retrato.png"),
                                   ("Ing. Guido Pérez", "guido_retrato.png"), ("Don Ramón", "donramon_retrato.png")], 240, 280)
MAPAS = tarjetas("mapa", [("Informática", "informatica_mini.jpg"), ("Tecnología", "tecnologia_mini.jpg"),
                          ("Entrada", "entrada_mini.jpg"), ("Navidad", "navidad_mini.jpg")], 320, 180)
NOTAS = "\n".join(f'<label class="nota"><input type="radio" name="nota" value="{v}" required><b>{v}</b><span>{t}</span></label>'
                  for v, t in enumerate(["Nada", "Poco", "Normal", "Me gustó", "¡Brutal!"], 1))
MEJORAS = "\n".join(f'<label class="chip"><input type="checkbox" name="mejorar" value="{t}"><span>{t}</span></label>'
                    for t in ["Golpes y movimientos", "Parecido de los peleadores", "Gráficos", "Música y voces",
                              "Controles", "Más mapas", "Más peleadores", "Que corra más fluido"])

HTML = r"""<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Tekken Univalle: tu opinión</title>
<style>
:root{--tinta:#0a0910;--panel:#17141f;--linea:#37313f;--hueso:#f6f1ea;--gris:#b9b2bd;--rojo:#d8143c;--vino:#6e0c24;--oro:#ffc428;--out:cubic-bezier(.23,1,.32,1)}
*{box-sizing:border-box;margin:0;padding:0}
body{background:var(--tinta);color:var(--hueso);font:16px/1.5 "Segoe UI",system-ui,sans-serif}
header{background:var(--vino);border-bottom:6px solid var(--rojo)}
.wrap{width:min(760px,100% - 32px);margin-inline:auto}
header .wrap{display:flex;align-items:center;gap:18px;padding-block:24px}
header img{width:76px;height:76px;flex:none}
h1,h2,legend,button{font-family:Bahnschrift,"Arial Narrow",system-ui,sans-serif;font-style:italic;text-transform:uppercase}
h1{font-size:clamp(28px,7vw,48px);line-height:1}
header p{color:#f3d9de;margin-top:6px}
main{padding-block:28px 48px}
fieldset{border:0;margin-bottom:34px}
legend,.titulo{display:block;font:italic 700 22px/1.2 Bahnschrift,"Arial Narrow",sans-serif;text-transform:uppercase;margin-bottom:12px}
small{color:var(--gris);font-size:14px;font-style:normal;text-transform:none;font-weight:400}
.notas{display:grid;grid-template-columns:repeat(5,1fr);gap:8px}
.cards{display:grid;grid-template-columns:repeat(4,1fr);gap:10px}
.chips{display:flex;flex-wrap:wrap;gap:8px}
label.nota,label.card,label.chip{position:relative;cursor:pointer;background:var(--panel);border:2px solid var(--linea);transition:transform 140ms var(--out),border-color 140ms ease,background-color 140ms ease}
label input{position:absolute;opacity:0;pointer-events:none}
.nota{display:flex;flex-direction:column;align-items:center;padding:12px 2px;text-align:center}
.nota b{font:italic 700 28px/1 Bahnschrift,sans-serif}
.nota span{font-size:13px;color:var(--gris)}
.card img{display:block;width:100%;height:auto}
.card span{display:block;padding:7px 4px;text-align:center;font-size:14px;line-height:1.25}
.chip{padding:10px 14px}
label:has(input:checked){border-color:var(--oro)!important;background:var(--vino)!important}
.nota:has(input:checked) span{color:var(--hueso)}
label:has(input:focus-visible),input:focus-visible,textarea:focus-visible,button:focus-visible,summary:focus-visible{outline:3px solid var(--oro);outline-offset:2px}
label:active{transform:scale(.97)}
input[type=text],textarea{width:100%;background:var(--panel);color:var(--hueso);border:2px solid var(--linea);padding:13px 14px;font:inherit}
textarea{min-height:110px;resize:vertical}
::placeholder{color:#948c9a}
button{border:0;cursor:pointer;font-size:20px;font-weight:700;padding:15px 28px;min-height:52px;background:var(--rojo);color:#fff;transition:transform 140ms var(--out),background-color 140ms ease}
button:active{transform:scale(.97)}
button.sec{background:var(--panel);border:2px solid var(--linea);font-size:16px}
@media (hover:hover) and (pointer:fine){label.nota:hover,label.card:hover,label.chip:hover{border-color:var(--gris)}button:hover{background:#f01a47}button.sec:hover{background:var(--linea)}}
#error{color:#ff8097;min-height:24px;margin-bottom:8px}
#gracias{text-align:center;padding:48px 0;transition:opacity 220ms var(--out),transform 220ms var(--out)}
@starting-style{#gracias{opacity:0;transform:translateY(8px)}}
#gracias h2{font-size:clamp(34px,9vw,60px);color:var(--oro)}
#gracias p{margin:10px 0 26px}
details{margin-top:40px;border-top:1px solid var(--linea);padding-top:16px;color:var(--gris)}
summary{cursor:pointer;padding:8px 0}
details div{display:flex;gap:10px;flex-wrap:wrap;margin-top:10px}
#lista{color:var(--hueso)}#lista h2{color:var(--oro);margin-top:18px;font-size:24px}#lista article{background:var(--panel);border:2px solid var(--linea);padding:12px 14px;margin-top:10px;overflow-wrap:anywhere}
[hidden]{display:none!important}
@media (max-width:560px){.cards{grid-template-columns:repeat(2,1fr)}.notas{gap:5px}.nota span{font-size:11px}button[type=submit]{width:100%}}
@media (prefers-reduced-motion:reduce){*{transition:none!important}}
</style>
</head>
<body>
<header><div class="wrap"><img src="__LOGO__" alt="Universidad del Valle"><div><h1>Tekken Univalle</h1><p>Cuéntanos qué te pareció. Toma un minuto.</p></div></div></header>
<main class="wrap">
<form id="form" novalidate>
<fieldset><legend>¿Te gustó el juego?</legend><div class="notas">__NOTAS__</div></fieldset>
<fieldset><legend>Tu peleador favorito</legend><div class="cards">__PELEADORES__</div></fieldset>
<fieldset><legend>Tu mapa favorito</legend><div class="cards">__MAPAS__</div></fieldset>
<fieldset><label class="titulo" for="inges">¿Qué inges quieres que metamos?</label><input type="text" id="inges" name="inges" maxlength="200" placeholder="Nombre y apellido, puedes poner varios"></fieldset>
<fieldset><legend>¿Qué mejorarías? <small>(marca varias)</small></legend><div class="chips">__MEJORAS__</div></fieldset>
<fieldset><label class="titulo" for="sugerencias">Tus sugerencias</label><textarea id="sugerencias" name="sugerencias" maxlength="800" placeholder="Un golpe, un mapa, una canción, algo que falló..."></textarea></fieldset>
<fieldset><label class="titulo" for="nombre">Tu nombre <small>(opcional)</small></label><input type="text" id="nombre" name="nombre" maxlength="80" autocomplete="off"></fieldset>
<p id="error" role="alert"></p>
<button type="submit">Enviar opinión</button>
</form>
<section id="gracias" hidden aria-live="polite"><h2>¡Gracias!</h2><p>Tu opinión quedó guardada.</p><button id="otra" type="button">Siguiente persona</button></section>
<details><summary>Para el organizador: <span id="total">0</span> respuestas en esta computadora</summary>
<div><button class="sec" id="ver" type="button">Ver respuestas</button><button class="sec" id="bajar" type="button">Descargar en Excel (CSV)</button></div><section id="lista" aria-live="polite"></section></details>
</main>
<script>
const CLAVE="tekken-opiniones",$=s=>document.querySelector(s);
const leer=()=>{try{return JSON.parse(localStorage.getItem(CLAVE))||[]}catch(e){return[]}};
const contar=()=>$("#total").textContent=leer().length;
const form=$("#form");
form.addEventListener("submit",e=>{
  e.preventDefault();
  const d=new FormData(form);
  if(!d.get("nota")){$("#error").textContent="Falta marcar si te gustó el juego (1 a 5).";form.querySelector("[name=nota]").focus();form.scrollIntoView();return}
  const fila={fecha:new Date().toLocaleString("es-BO"),nota:d.get("nota"),peleador:d.get("peleador")||"",mapa:d.get("mapa")||"",inges:d.get("inges"),mejorar:d.getAll("mejorar").join(", "),sugerencias:d.get("sugerencias"),nombre:d.get("nombre")};
  try{localStorage.setItem(CLAVE,JSON.stringify([...leer(),fila]))}
  catch(err){$("#error").textContent="No se pudo guardar. Abre el formulario en Chrome o Edge, sin modo incógnito.";return}
  form.reset();$("#error").textContent="";form.hidden=true;$("#gracias").hidden=false;contar();scrollTo(0,0);
});
form.addEventListener("change",()=>$("#error").textContent="");
$("#otra").onclick=()=>{$("#gracias").hidden=true;form.hidden=false;scrollTo(0,0)};
$("#bajar").onclick=()=>{
  const filas=leer();if(!filas.length){alert("Todavía no hay respuestas.");return}
  const cols=Object.keys(filas[0]);
  // las celdas que empiezan con = + - @ se marcan como texto para que Excel no las ejecute
  const celda=v=>{v=String(v??"");if(/^[=+\-@]/.test(v))v="'"+v;return'"'+v.replace(/"/g,'""')+'"'};
  const csv="\ufeff"+[cols,...filas.map(f=>cols.map(c=>f[c]))].map(f=>f.map(celda).join(";")).join("\r\n");
  const a=document.createElement("a");a.href=URL.createObjectURL(new Blob([csv],{type:"text/csv;charset=utf-8"}));a.download="opiniones_tekken.csv";a.click();URL.revokeObjectURL(a.href);
};
$("#ver").onclick=()=>{
  const filas=leer(),lista=$("#lista"),crear=(t,x)=>{const e=document.createElement(t);e.textContent=x;return e};
  lista.replaceChildren();
  if(!filas.length){lista.append(crear("p","Todavía no hay respuestas."));return}
  const media=filas.reduce((s,f)=>s+Number(f.nota),0)/filas.length;
  lista.append(crear("h2","Nota promedio: "+media.toFixed(1)+" de 5"));
  const nombres={peleador:"Peleador",mapa:"Mapa",inges:"Inges que piden",mejorar:"Mejorar",sugerencias:"Sugerencias"};
  filas.slice().reverse().forEach(f=>{
    const a=crear("article","");
    a.append(crear("b",(f.nombre||"Anónimo")+": "+f.nota+"/5"));
    for(const k in nombres)if(f[k])a.append(crear("p",nombres[k]+": "+f[k]));
    lista.append(a);
  });
};
contar();
</script>
</body>
</html>
"""

for marca, valor in (("__LOGO__", logo()), ("__NOTAS__", NOTAS), ("__PELEADORES__", PELEADORES), ("__MAPAS__", MAPAS), ("__MEJORAS__", MEJORAS)):
    HTML = HTML.replace(marca, valor)
salida = os.path.expanduser("~/Downloads/Formulario_TekkenUnivalle.html")
open(salida, "w", encoding="utf-8").write(HTML)
print(salida, os.path.getsize(salida) // 1024, "KB")
