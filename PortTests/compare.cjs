const fs=require('fs'),ts=require('typescript'),cache={};
const {createHash}=require('node:crypto'),path=require('node:path');
function get(path){
 path=require('path').resolve(path);
 if(cache[path])return cache[path];
 let s=ts.transpileModule(fs.readFileSync(path+'.ts','utf8'),{compilerOptions:{target:ts.ScriptTarget.ES2022,module:ts.ModuleKind.CommonJS}}).outputText;
 let exports=cache[path]={}; new Function('exports','require',s)(exports,r=>get(require('path').resolve(require('path').dirname(path),r)));return exports;
}
const root=path.resolve(__dirname,'../../src/game')+'/', a=get(root+'animation/clips'),m=get(root+'combat/moves'),p=get(root+'progression/data'),k=get(root+'animation/pose').RIG_KEYS;
const out=path.resolve(__dirname,'../Assets/AstralSurge/Scripts')+'/', f=x=>Number(x.toFixed(6))+'f',q=JSON.stringify;

const read=path=>fs.readFileSync(out+path,'utf8');
const raw=read('Moves.cs'),motion=read('MotionData.cs'),scene=read('../../versa 1.unity');
let checks=0;
function test(v,name){if(!v)throw Error(name);checks++}
for(const r of Object.values(m.MOVES)){
let ln=raw.split('\n').find(l=>l.includes('new("'+r.id+'"'));let fields=ln.split(', ').slice(1).map(parseFloat);
let expected=['windup','active','recover','power','range','arc','knock','knockUp','stun','lunge','hitstop','cost','gain'].map(x=>r[x]).concat(m.CANCEL_RULES[r.id].delay);
expected.forEach((v,i)=>test(v===fields[i],r.id+i));test(ln.includes('Strike.'+(r.chain||'None')+', '+!!r.heavy+')'),r.id)
}
// The Unity art pass in c20a94f intentionally changed these seven clips.
// Pin the entire constructor, including timing, loop flag and every pose.
const unityClips={
 idle:'de7d3e39ea08504c51894de8368027f07640ab16f24cd0ac2fa4fd3393b7092e',
 charge:'4cee48720c27ae5d2f31482fa60c3c8bd95146f565fed82d8391aa00b033db6f',
 light1:'193ad1ddb673f2dabedfa04223220b53abde23259f92b2da61bfd295922f6345',
 light2:'d39a97cf36b13f3590f08dfdd0c603b037a4fa0c20c201b37508480069661c4f',
 light3:'dc87ae0cbc7ece301e880aa64d2dea7ef4d8ee2feae06bf76eef8c40495c5fec',
 light4:'f9003e1a4890297d60dc6e974de26ac1f6ca3b2846f9e66c9dee68dc96360832',
 heavy:'c9b8aca3d07f3ca13d6787b50942ed01cca5819917ad91d57ec6c02b8cf86094'
};
const clips={...a.CLIPS,...a.MOVE_CLIPS};
for(const name of Object.keys(unityClips))test(name in clips,name+' missing reference');
for(const [name,clip] of Object.entries(clips)){
 const parts=motion.split('["'+name+'"]=');
 test(parts.length===2,name+' missing or duplicated');
 const chunk=parts[1].split('}),')[0].replace(/\s/g,'');
 if(unityClips[name]){
  test(createHash('sha256').update(chunk).digest('hex')===unityClips[name],name+' Unity keyframes');
 }else{
  test(chunk.startsWith('new('+f(clip.duration)+','+clip.loop+','),name+' duration/loop');
  const rows=Array.from(chunk.matchAll(/newfloat\[\]\{([^}]+)\}/g),x=>x[1]);
  test(rows.length===clip.keys.length,name+' key count');
  clip.keys.forEach((r,i)=>test(rows[i]===[r.t,...k.map(x=>r.pose[x])].map(f).join(','),name+' key '+i));
 }
}
for(let n of ['Fighter','FollowCamera','Target','ArenaOne']){
 let guid=read(n+'.cs.meta').match(/guid: (\w+)/)[1];test(scene.includes(guid),n)
}
const rig=['Hips','Head','Spine',...['Left','Right'].flatMap(side=>
 ['Arm','ForeArm','Hand','UpLeg','Leg','Foot'].map(b=>side+b)),...Array.from({length:8},(_,i)=>'Tail'+i)];
for(const n of ['Kael Arden','Lyra Voss']){
 const b=fs.readFileSync(out+'../Models/'+n+'.glb');
 const j=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)));
 for(const bone of [...rig,'Chest','Neck'])test(j.nodes.some(x=>x.name===bone),n+' '+bone);
}
for(const n of ['Azul','Vinho']){
 const prefix='../Resources/Heroes/'+n,prefab=read(prefix+'.prefab');
 const meshGuid=read(prefix+'Body.asset.meta').match(/guid: (\w+)/)[1];
 test(prefab.includes('m_Mesh: {fileID: 4300000, guid: '+meshGuid+','),n+' mesh');
 const bones=prefab.split('m_Bones:')[1].split('m_BlendShapeWeights:')[0];
 const objects=prefab.split(/^--- !u!/m);
 const transforms=new Map(objects.filter(x=>x.startsWith('4 &')).map(x=>
  [x.match(/m_GameObject: \{fileID: (\d+)/)[1],x.match(/^4 &(\d+)/)[1]]));
 for(const bone of [...rig,'Spine02']){
  const go=objects.find(x=>x.startsWith('1 &')&&x.match(/m_Name: ([^\r\n]+)/)?.[1]===bone);
  const id=go&&transforms.get(go.match(/^1 &(\d+)/)[1]);
  test(id&&bones.includes('{fileID: '+id+'}'),n+' skin '+bone);
 }
}
console.log(checks,'data/scene checks OK')
