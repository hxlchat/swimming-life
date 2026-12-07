const fs=require('node:fs');const path=require('node:path');
const root=path.resolve(__dirname,'..'),out=path.join(root,'dist');
fs.renameSync(path.join(out,'conbini.html'),path.join(out,'index.html'));
for(const f of ['data.js','engine.js','guide.js','visual.js','app.js','scene.js','fullscreen.js'])fs.copyFileSync(path.join(root,f),path.join(out,f));
fs.cpSync(path.join(root,'assets'),path.join(out,'assets'),{recursive:true});
