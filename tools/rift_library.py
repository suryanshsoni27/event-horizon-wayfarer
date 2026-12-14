"""Build a portable, offline chapter picker beside the five game recordings."""

from pathlib import Path
from argparse import ArgumentParser
import base64
import json
import subprocess

ROOT = Path(__file__).resolve().parents[1]
PAGE = """<!doctype html>
<html lang="en">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Wayfarer • Field recordings</title>
<style>
*{box-sizing:border-box}
:root{color-scheme:dark;--ice:#83e5d3;--rust:#ffbd77;--line:#283842}
body{margin:0;background:#080e15;color:#f0eee6;font:16px system-ui,sans-serif}
main{max-width:1660px;padding:3.3vw 4vw;margin:auto}
header,.meta,nav,button{display:flex;align-items:center}
header{border-bottom:1px solid var(--line);padding-bottom:20px;justify-content:space-between}
header b{font-size:20px;letter-spacing:.18em}
.tag,small,time,header span{font:600 12px ui-monospace,monospace;letter-spacing:.07em;color:var(--ice)}
header b:before{content:"";display:inline-block;width:26px;height:4px;background:var(--rust);vertical-align:middle;margin:0 12px 3px 0}
nav{gap:8px;padding:25px 0;flex-wrap:wrap}
button,input{font:inherit;color:inherit;background:transparent;cursor:pointer;border:1px solid var(--line);padding:12px 15px;border-radius:6px}
button:hover,button:focus-visible{border-color:var(--ice)}
nav button{background:#101d27;font-weight:550;font-size:14px}
nav button[aria-selected=true]{background:var(--ice);color:#0a1b20}
section{display:grid;grid-template-columns:minmax(0,2.7fr) minmax(310px,1fr);gap:28px}
video{width:100%;aspect-ratio:16/9;background:#020409;border-radius:9px;display:block}
.meta{justify-content:space-between;margin:26px 0 12px;gap:14px}
a,time{color:var(--rust)}a{font-size:14px}
h1{font-weight:620;font-size:clamp(29px,3.1vw,54px);letter-spacing:-.035em;margin:4px 0}
p{color:#b0c4cd;margin:7px 0 20px;line-height:1.5;max-width:66ch}
aside{background:#0d1620;padding:16px 12px;border:1px solid var(--line);border-radius:9px;min-width:0;align-self:start}
input{background:#08111a;width:100%;cursor:text;margin-bottom:12px;font-size:15px}
#rows{overflow-y:auto;max-height:clamp(315px,64vh,760px);scrollbar-color:#43606a #0d1620}
#rows button{width:100%;text-align:left;border:0;border-radius:0;border-top:1px solid #20313b;gap:12px}
#rows button:hover,#rows button[aria-current=true]{background:#1c3440}
#rows small{font-weight:400;letter-spacing:0;display:block;margin-top:5px;color:#a7c3cc}
#rows button[aria-current=true]{box-shadow:inset 3px 0 var(--ice)}
#rows span{font-size:15px;font-weight:570}#rows time{font-size:12px}
footer{color:#7c97a5;font-size:13px;padding:20px 0;border-top:1px solid var(--line);margin-top:20px}
@media(max-width:900px){section{display:block}aside{margin-top:24px}header span{font-size:10px}header b{font-size:14px}nav{padding:17px 0}nav button{padding:9px;font-size:12px}#rows{max-height:380px}.meta{margin-top:16px}}
</style>
<main>
<header><b>WAYFARER</b><span>96 WORLDS &nbsp; / &nbsp; 32 SYSTEMS</span></header>
<nav aria-label="Recordings" id="reels" role="tablist"></nav>
<section>
<div><video controls playsinline preload="metadata" id="viewer"></video>
<div class="meta"><div class="tag" id="tag"></div><a id="direct" download>Save MP4</a></div>
<h1 id="name"></h1><p id="note"></p></div>
<aside><input id="search" type="search" placeholder="Find a world, site or trial" aria-label="Search all chapters">
<div id="rows"></div></aside>
</section>
<footer>Recorded in the Mac player with scripted controls and staged encounters. Keep these five MP4 files beside this page for offline playback.</footer>
</main>
<script>
const reels=__REELS__, $=s=>document.getElementById(s), vid=$('viewer');
let current=-1,mark=-1;
const clock=x=>Math.floor(x/60)+':'+('0'+Math.floor(x%60)).slice(-2);
function choose(i,j,play){
 const movie=reels[i],pos=movie.scenes[j].t;
 if(i!==current){
    current=i;
    vid.pause();vid.poster=movie.poster;vid.src=movie.path;
    $('direct').href=movie.path;
    Array.from($('reels').children).forEach((b,n)=>b.setAttribute('aria-selected',String(n===i)));
    list();
 }
 vid.currentTime=pos;
 mark=-1;details(pos,true);
 if(play)vid.play().catch(()=>{});
}
function details(s,align=false){
 const movie=reels[current];
 let j=0;while(j+1<movie.scenes.length && movie.scenes[j+1].t<=s+.002)j++;
 if(mark===j&&!align)return;
 mark=j;
 const now=movie.scenes[mark];
 $('tag').textContent=movie.title.toUpperCase()+'    /    '+(now.system||'ARENA')+'    /    '+clock(now.t);
 $('name').textContent=now.name;
 $('note').textContent=now.summary;
 Array.from($('rows').children).forEach(b=>{
    let sel=b.id==='item'+current+'-'+j;
    b.setAttribute('aria-current',String(sel));
    if(sel&&align)$('rows').scrollTop=b.offsetTop-$('rows').offsetTop-60;
 });
}
function list(){
 const search=$('search').value.toLowerCase().trim(),box=$('rows');
 box.replaceChildren();
 reels.forEach((r,i)=>r.scenes.forEach((s,j)=>{
    if(!search&&i!==current||search&&![s.name,s.place,s.system].join(' ').toLowerCase().includes(search))return;
    const b=document.createElement('button'),t=document.createElement('time'),n=document.createElement('span'),p=document.createElement('small');
    t.textContent=clock(s.t);n.textContent=s.name;p.textContent=(search?r.title+'   /   ':'')+s.place;n.appendChild(p);
    b.id='item'+i+'-'+j;b.append(t,n);b.onclick=()=>{choose(i,j,true)};box.appendChild(b);
 }));
 if(!box.childElementCount)box.textContent='No chapters found.';
 mark=-1;details(vid.currentTime||0);
}
reels.forEach((r,i)=>{const b=document.createElement('button');b.textContent=r.title;b.setAttribute('role','tab');b.onclick=()=>{$('search').value='';choose(i,0,true);list()};$('reels').appendChild(b)});
vid.ontimeupdate=()=>details(vid.currentTime);
vid.onended=()=>{if(current+1<reels.length)choose(current+1,0,true)};
$('search').oninput=list;
choose(4,0,false);
</script>
</html>"""


def make(folder):
    worlds = json.loads((ROOT / "UnityProject/Assets/Resources/PlanetChronicles.json").read_text())[
        "worlds"
    ]
    labels = ["The thorn court", "Under the glass", "Frost in the lungs", "Break the Ark"]
    locations = ["Brindle", "Cinder", "Nivalis", "Orbital front"]
    captions = [
        "Watch for roots forming around the pilot’s last position. Leave the rings or time a reversal.",
        "Move across the glowing fault before the glass bursts. The Sunbreaker protects its throat behind a fan of spines.",
        "The Glacier Titan raises an ice field. Watch the gaps between columns as the pattern takes shape.",
        "Bank Petrel above the planet, guard against the Ark’s pulse and build up enough flux to release Eclipse.",
    ]
    reels = []
    for i in range(5):
        film = next(folder.glob(f"0{i+1}-*.mp4"))
        data = json.loads(
            subprocess.check_output(
                ["ffprobe", "-v", "error", "-show_chapters", "-of", "json", str(film)]
            )
        )
        if len(data["chapters"]) != (4 if i == 4 else 24):
            raise ValueError(film)
        chapters = []
        for j, row in enumerate(data["chapters"]):
            if i == 4:
                entry = dict(
                    name=labels[j],
                    place=locations[j],
                    system=locations[j].upper(),
                    summary=captions[j],
                )
            else:
                idx = i * 24 + j
                w = worlds[idx]
                system = [
                    "Solace",
                    "Kestrel",
                    "Orison",
                    "Caldera",
                    "Lyra",
                    "Vantage",
                    "Vega Reach",
                    "Sable",
                    "Iridia",
                    "Talos",
                    "Merope",
                    "Aurelia",
                    "Drifter",
                    "Vesper",
                    "Arcadia",
                    "Perseus",
                ][(idx // 3) % 16] + (" II" if idx >= 48 else "")
                if row["tags"]["title"].split(" / ")[0] != w["name"]:
                    raise ValueError(w["name"])
                entry = dict(
                    name=w["name"], place=w["place"], system=system.upper(), summary=w["brief"]
                )
            entry["t"] = float(row["start_time"])
            chapters.append(entry)
        poster = subprocess.check_output(
            [
                "ffmpeg",
                "-loglevel",
                "error",
                "-ss",
                "12.5" if i == 4 else "4.4",
                "-i",
                str(film),
                "-frames:v",
                "1",
                "-vf",
                "scale=960:-2",
                "-f",
                "image2pipe",
                "-c:v",
                "mjpeg",
                "pipe:1",
            ]
        )
        reels.append(
            dict(
                path=film.name,
                poster="data:image/jpeg;base64," + base64.b64encode(poster).decode(),
                title="Rift Trials" if i == 4 else f"Worlds {i*24+1:02}–{i*24+24}",
                scenes=chapters,
            )
        )
    (folder / "Watch.html").write_text(
        PAGE.replace("__REELS__", json.dumps(reels).replace("</", "<\\/"))
    )


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, nargs="?", default=ROOT / "archive/Wayfarer-Rift")
    make(parser.parse_args().folder)
