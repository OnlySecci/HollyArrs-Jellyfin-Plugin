const {JSDOM} = require('jsdom');
const assert = require('node:assert/strict');
const {readFileSync} = require('node:fs');
const {window:w} = new JSDOM('<div class="searchFields"><input id="searchTextInput" value="Dark"></div>',{runScripts:'outside-only'});
const one = s => w.document.querySelector(s);
w.HTMLDialogElement.prototype.showModal = function(){this.open=true;};
w.ApiClient = {accessToken:()=> 'test',getCurrentUserId:()=> 'uid',getUrl:p=>p};
let sent;
w.fetch = async (path,options) => {
  assert.equal(options.headers.Authorization, 'MediaBrowser Token="test"');
  if (options.body) sent=JSON.parse(options.body);
  const data=path.endsWith('Options') ? {allowed:true,account:'Tester',qualities:{show:[{id:'standard'}]},
    folders:[{kind:'show',id:7,path:'/series'},{kind:'movie',id:8,path:'/movies'}]} :
    {movies:[{name:'Existing',title_id:5,ids:{tmdb:'1'}}],shows:[{name:'Dark',ids:{tmdb:'70523'}}]};
  return {ok:true,json:async()=>data};
};
w.eval(readFileSync('holyarrs.js','utf8'));
const tick=()=>new Promise(resolve=>setImmediate(resolve));
(async()=>{
  one('.haLaunch').click();
  await tick();
  assert.equal(one('article small').textContent,'Vorhanden');
  assert.equal(one('article button'),null);
  one('select').value='show';
  one('select').dispatchEvent(new w.Event('change'));
  await tick();
  one('article button').click();
  const folder=one('option[value="7"]').parentElement;
  assert.equal(folder.options.length,2);
  folder.value='7';
  one('label input').value='2, 3x5, 3x5';
  one('div button.primary').click();
  await tick();
  assert.deepEqual(sent,{kind:'show',id:'tmdb:70523',library_folder_id:7,quality:'standard',seasons:[2],episodes:[{season:3,episodes:[5]}]});
  console.log('Dialog OK');
})().catch(e=>{console.error(e); process.exitCode=1;});
