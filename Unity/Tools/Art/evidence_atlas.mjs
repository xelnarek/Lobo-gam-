// Original lettering and patterns for the physical props. Run from repo root with Node and Inkscape.
import {spawnSync} from 'node:child_process';
const ink='#152e3b',cream='#f2e4bb',red='#a13721',blue='#165464';
let svg='<svg xmlns="http://www.w3.org/2000/svg" width="2048" height="1024"><defs>';
svg+='<pattern id="weave" width="6" height="6" patternUnits="userSpaceOnUse"><path d="M-1 1L4 6M2 -2L8 4" stroke="#fff" opacity=".14" stroke-width="1.5"/></pattern>';
svg+='<pattern id="grid" width="21" height="21" patternUnits="userSpaceOnUse"><path d="M21 0H0V21" fill="none" stroke="#5b889b" stroke-width="1" opacity=".42"/></pattern></defs>';
const box=(x,y,w,h,c)=>svg+='<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" fill="'+c+'"/>';
const text=(x,y,size,t,c=ink,font='DejaVu Sans',anchor='middle')=>svg+='<text x="'+x+'" y="'+y+'" font-size="'+size+'" fill="'+c+'" font-family="'+font+'" font-weight="bold" text-anchor="'+anchor+'">'+t+'</text>';
function tile(n,color){
 if(n)svg+='</g>';
 svg+='<g transform="translate('+512*(n%4)+' '+256*Math.floor(n/4)+')">';
 box(0,0,512,256,color);
}
function stamp(x,y,t){
 svg+='<g transform="translate('+x+' '+y+') rotate(-12)" opacity=".91">';
 svg+='<rect x="-65" y="-25" width="130" height="50" rx="4" fill="none" stroke="'+red+'" stroke-width="5"/>';
 text(0,9,24,t,red);svg+='</g>';
}
tile(0,'#f9edcb');box(0,0,512,256,'url(#grid)');box(56,0,2,256,'#b96457');
svg+='<g transform="rotate(-3 256 128) skewX(-5)">';
text(86,57,37,'PIOTR!',red,'URW Bookman','start');
for(const [i,t] of ['chleb','mleko','ogórki kiszone'].entries()){
 text(88,108+54*i,39,t,'#103457','URW Bookman','start');
 svg+='<path d="M33 '+(91+i*54)+'l8 9 15 -18" stroke="'+blue+'" stroke-width="4" fill="none"/>';
}
svg+='</g>';stamp(394,82,'PILNE');
const notes=[
 ['KIOSK • IKARA','Sprzedam domofon','Oględziny po wcześniejszym','domofonowaniu.','DZWONIĆ'],
 ['WSPÓLNOTA','Uchwała o huśtawce','Prawy wychył wymaga','zgody zarządu.','NR 7B'],
 ['PRALNIA','Zaginęła skarpetka','Druga nadal','składa zeznania.','PILNE'],
 ['ŁAWKA NR 4','Rezerwacja','Dla komisji do spraw','wolnych miejsc.','ZAJĘTE'],
 ['GARAŻE','Zgubiono klucz','Znalazca proszony','o odkręcenie tabliczki.','BOKS 4']
];
notes.forEach(([h,t,a,b,s],i)=>{
 tile(1+i,['#efe0b3','#e1e4d7','#f7d8b3','#f9e9c5','#dce1ce'][i]);
 const c=[blue,ink,red,blue,ink][i];
 box(18,18,476,44,c);text(256,49,26,h,cream);
 text(29,111,34,t,c,'URW Bookman','start');
 box(30,124,450,2,c);
 text(30,160,24,a,ink,'DejaVu Sans','start');text(30,194,24,b,ink,'DejaVu Sans','start');
 stamp(417,201,s);
});
tile(6,'#faf2d7');
text(256,50,29,'PARAGON   /   0000');
for(const [i,t] of ['1 GODZINA     1 x 60 MIN','RABAT             60 MIN','DO ZWROTU          0 MIN'].entries())
 text(256,100+i*38,26,t,ink,'DejaVu Sans Mono');
for(let i=0;i<62;i++)box(100+i*5,198,i%3+1,36,ink);
tile(7,cream);box(0,0,512,72,red);text(72,54,46,'A',cream);
text(302,51,32,'STUDIO  •  B',cream);
text(256,128,40,'OSTATNIA TAŚMA',ink,'URW Bookman');
box(0,152,512,5,blue);box(0,163,512,6,blue);box(0,177,512,8,blue);
text(253,226,28,'C 60     /     02:17',red);
tile(8,'#1b3853');
for(const x of [36,212,340,468]){box(x,0,18,256,'#2c6076');box(x+22,0,5,256,cream);}
for(const y of [26,173]){box(0,y,512,42,'#215164');box(0,y+20,512,3,cream);box(0,y+49,512,4,'#e77143');}
box(0,0,512,256,'url(#weave)');
tile(9,'#b57b42');box(0,0,512,256,'url(#weave)');
box(23,16,466,224,'#f9dc97');box(28,21,456,214,'#8e3c21');
text(256,66,29,'PIEKARNIA',cream);text(256,138,48,'POD KŁOSEM',cream,'URW Bookman');
text(256,191,28,'CHLEB • BUŁKI',cream);text(256,222,16,'REKLAMACJE DO OSTATNIEGO OKRUSZKA',cream);
tile(10,'#154b50');box(0,20,512,7,cream);box(0,229,512,7,cream);
text(256,92,42,'KAWA DAMIANA',cream,'URW Bookman');text(256,190,92,'10/10',cream);
tile(11,'#aa843c');
for(const r of [109,94])svg+='<circle cx="256" cy="128" r="'+r+'" fill="none" stroke="#ffe897" stroke-width="4"/>';
text(256,143,98,'1','#fff2b0','URW Bookman');text(256,189,37,'ZŁ','#ffe6a4');
for(let i=0;i<3;i++){
 tile(12+i,i===1?'#8f3120':'#094c54');
 for(const y of [17,232])box(0,y,512,7,cream);
 text(256,61,28,'ZAPAS  •  1986',cream);
 text(256,177,136,i+1,cream,'URW Bookman');
 text(256,212,23,['WIEPRZOWINA','GULASZ','PASZTET'][i],cream);
}
tile(15,ink);
const swatches=['#1b2931','#d4cbb0','#473324','#b13728','#78422a','#b78046','#deb070','#f7ecd0','#25485d','#387187','#c18d39','#ebc769','#888f89','#eff4e5','#315d51','#642819'];
swatches.forEach((c,i)=>box(i*32,0,32,32,c));
box(0,32,512,224,'#e5d6ad');box(0,32,512,224,'url(#grid)');
box(49,32,2,224,'#be6c59');
text(70,94,34,'19:08  DO NIEJ',ink,'URW Bookman','start');
text(70,148,34,'19:09  ZNOWU',ink,'URW Bookman','start');
svg+='<g transform="rotate(-3 253 206)">';
text(266,214,34,'ASI ANI SŁOWA',red,'URW Bookman');
svg+='</g><g transform="translate(434 118) rotate(24)" fill="#775532" opacity=".8"><path d="M-25 16Q0-26 25 16Q39 47 0 34Q-39 47-25 16Z"/>';
for(const [x,y] of [[-32,-6],[-12,-23],[10,-24],[31,-8]])svg+='<ellipse cx="'+x+'" cy="'+y+'" rx="8" ry="13"/>';
svg+='</g>';
svg+='</g></svg>';
const result=spawnSync('inkscape',['--pipe','--export-type=png','--export-filename=Unity/Assets/Resources/AdventureMaterials/Evidence.png'],{input:svg,encoding:'utf8'});
if(result.status!==0)throw Error(result.stderr);
