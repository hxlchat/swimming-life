const GUIDE=[
{title:"第一颗种子",story:"你在旧村庄的土壤中发现了一颗温热的种子。也许，它能改变你的命运。",hint:"前往种植点，靠近后点击「种下种子」。",target:"#plantBtn",done:s=>s.planted},
{title:"第一滴水",story:"种子需要水才能苏醒。每一滴水都会积累树龄、经验与生命精华。",hint:"先到水井取水，再回种植点浇第一滴水。",target:s=>s.water>=1?"#growBtn":"#gatherBtn",done:s=>s.drops>=1},
{title:"生命的萌芽",story:"细小的绿芽正在突破泥土。继续照顾它。",hint:"在水井取水，再回树旁浇灌，累计4滴。",target:s=>s.water>=1?"#growBtn":"#gatherBtn",done:s=>s.drops>=4,progress:s=>[s.drops,4]},
{title:"村庄的水井",story:"水是成长的根源。取水可以无限进行，不需要等待。",hint:"走到水井旁点击「取水」。",target:"#gatherBtn",done:s=>!!s.guideCollected},
{title:"第一项科技",story:"树木成长产生经验，可以用经验强化种植效率。",hint:"累计获得8经验，打开技能窗口，一次性解锁「木桶」。",target:s=>s.r.xp>=8?'[data-open="skills"]':s.water>=1?"#growBtn":"#gatherBtn",skill:"bucket",done:s=>(s.skills.bucket||0)>0,progress:s=>[s.r.xp,8]},
{title:"让根须更强壮",story:"木桶只需解锁一次，每次取水从1滴提高到3滴；之后可选择水桶容量强化。接下来强化每滴水的生长效率。",hint:"积累10经验，购买「根须吸水」。",target:s=>s.r.xp>=10?'[data-open="skills"]':s.water>=1?"#growBtn":"#gatherBtn",skill:"rootswater",done:s=>(s.skills.rootswater||0)>0,progress:s=>[s.r.xp,10]},
{title:"收集晨露",story:"随着树木成长，生命精华不断积累。晨露可以自动补充水滴库存。",hint:"积累12生命精华，购买「晨露收集」。",target:s=>s.r.essence>=12?'[data-open="skills"]':s.water>=1?"#growBtn":"#gatherBtn",skill:"dew",done:s=>(s.skills.dew||0)>0,progress:s=>[s.r.essence,12]},
{title:"第一场细雨",story:"你终于可以让自然替你浇水了。细雨每秒消耗1滴水；晨露一级只提供0.5滴/秒，可再升级或手动补水。",hint:"积累35经验，购买「细雨术」。",target:s=>s.r.xp>=35?'[data-open="skills"]':s.water>=1?"#growBtn":"#gatherBtn",skill:"rain",done:s=>(s.skills.rain||0)>0,progress:s=>[s.r.xp,35]},
{title:"树下的新世界",story:"树高达到2米后，村庄草原开放探索。种树仍然是主要成长方式。",hint:"继续浇水，直到树高达到2米。",target:s=>s.water>=1?"#growBtn":"#gatherBtn",done:s=>s.tree>=2,progress:s=>[s.tree,2]}
];
function guideStep(s){if(s.guideSkipped||s.guideComplete||s.w>0)return -1;return GUIDE.findIndex(g=>!g.done(s))}
if(typeof module!=="undefined")module.exports={GUIDE,guideStep};