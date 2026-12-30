const fs=require('fs'),ts=require(require('path').resolve('node_modules/typescript')),cache={};
function get(path){
 path=require('path').resolve(path);
 if(cache[path])return cache[path];
 let s=ts.transpileModule(fs.readFileSync(path+'.ts','utf8'),{compilerOptions:{target:ts.ScriptTarget.ES2022,module:ts.ModuleKind.CommonJS}}).outputText;
 let exports=cache[path]={}; new Function('exports','require',s)(exports,r=>get(require('path').resolve(require('path').dirname(path),r)));return exports;
}
const root='src/game/', a=get(root+'animation/clips'),m=get(root+'combat/moves'),p=get(root+'progression/data'),k=get(root+'animation/pose').RIG_KEYS;
const out='My project (5)/Assets/AstralSurge/Scripts/', f=x=>Number(x.toFixed(6))+'f',q=JSON.stringify;

const read=path=>fs.readFileSync(out+path,'utf8');
const raw=read('Moves.cs'),motion=read('MotionData.cs'),scene=read('../../versa 1.unity');
let checks=0;
function test(v,name){if(!v)throw Error(name);checks++}
for(const r of Object.values(m.MOVES)){
let ln=raw.split('\n').find(l=>l.includes('new("'+r.id+'"'));let fields=ln.split(', ').slice(1).map(parseFloat);
let expected=['windup','active','recover','power','range','arc','knock','knockUp','stun','lunge','hitstop','cost','gain'].map(x=>r[x]).concat(m.CANCEL_RULES[r.id].delay);
expected.forEach((v,i)=>test(v===fields[i],r.id+i));test(ln.includes('Strike.'+(r.chain||'None')+', '+!!r.heavy+')'),r.id)
}
for(const [name,clip] of Object.entries({...a.CLIPS,...a.MOVE_CLIPS})){
let chunk=motion.split('["'+name+'"]=')[1].split('}),')[0];test(chunk.startsWith('new('+f(clip.duration)+','+clip.loop),'duration');
for(let r of clip.keys)test(chunk.includes([r.t,...k.map(x=>r.pose[x])].map(f).join(',')),name)}
for(let n of ['Fighter','FollowCamera','Target','ArenaOne']){
let guid=read(n+'.cs.meta').match(/guid: (\w+)/)[1];test(scene.includes(guid),n)}
for(let n of ['Kael Arden','Lyra Voss']){
let b=fs.readFileSync(out+'../Models/'+n+'.glb');let j=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)));
for(let bone of JSON.parse('['+read('FightPose.cs').match(/Names=\{(.*?)\}/)[1]+']'))test(j.nodes.some(x=>x.name==bone),bone)
}
console.log(checks,'data/scene checks OK')
