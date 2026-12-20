const {JSDOM} = require('jsdom');
const assert = require('node:assert/strict');
const {readFileSync} = require('node:fs');
const {window:w} = new JSDOM('<div id="searchPage"><div class="searchFields"><input id="searchTextInput"></div><div class="searchResults">Bibliothek</div></div>',{runScripts:'outside-only'});
const one = s => w.document.querySelector(s);
w.HTMLDialogElement.prototype.showModal = function(){this.open=true;};
w.HTMLDialogElement.prototype.close = function(){this.onclose();};
w.ApiClient = {accessToken:()=> 'test',getCurrentUserId:()=> 'uid',getUrl:p=>p};
let sent, calls=[], old=[];
w.fetch = async (path,options) => {
  calls.push(path);
  assert.equal(options.headers.Authorization, 'MediaBrowser Token="test"');
  if (options.body) sent=JSON.parse(options.body);
  if (path.endsWith('q=Alt')) await new Promise(resolve=>old.push(resolve));
  const data=path.endsWith('Options') ? {allowed:true,account:'Tester',qualities:{movie:[{id:'own-hd',name:'HD'},{id:'4k'}],show:[{id:'standard'}]},
    folders:[{kind:'show',id:7,path:'/series'},{kind:'movie',id:8,path:'/movies'}]} :
    {movies:[{name:'Existing',title_id:5,ids:{tmdb:'1'}},{name:'Dark Night',ids:{tmdb:'2'}},{name:'Pending',ask:{mine:true},ids:{tmdb:'3'}}],
     shows:[{name:path.endsWith('q=Alt')?'Alt':'Dark',ids:{tmdb:'70523'},poster:'https://image.tmdb.org/t/p/w500/demo.jpg'}]};
  return {ok:true,json:async()=>data};
};
w.eval(readFileSync('holyarrs.js','utf8'));
const wait=ms=>new Promise(resolve=>setTimeout(resolve,ms));
function type(q){
  one('input').value=q;
  one('input').dispatchEvent(new w.Event('input',{bubbles:true}));
}
(async()=>{
  assert.equal(one('.haSection'),null);
  type('Alt');
  await wait(550);
  assert.equal(old.length,2);
  type('D'); type('Da'); type('Dark');
  one('.searchResults').className='noItemsMessage';
  await wait(560);
  old.forEach(resolve=>resolve());
  await wait(5);
  assert.equal(calls.length,6);
  assert.equal(one('dialog'),null);
  assert.equal(one('.searchFields + section h2').textContent,'HolyArrs');
  assert.equal(one('.noItemsMessage').textContent,'Bibliothek');
  assert.equal(w.document.querySelectorAll('.haCard').length,3);
  assert.equal(one('.haName').textContent,'Dark');
  assert.equal(one('.haState').textContent,'Angefordert');
  assert.match(one('img').src,/w342/);
  one('.haLaunch').click();
  assert.equal(one('dialog select'),null);
  assert(!one('dialog').textContent.includes('/series'));
  one('label input').value='2, 3x5, 3x5';
  one('dialog button.primary').click();
  await wait(10);
  assert.deepEqual(sent,{kind:'show',id:'tmdb:70523',seasons:[2],episodes:[{season:3,episodes:[5]}]});
  one('dialog button').click();
  assert.equal(one('.haCard .haState').textContent,'Angefordert');
  one('.haLaunch').click();
  const choices=one('dialog select');
  assert.equal(choices.options.length,2);
  assert.equal(choices.value,'own-hd');
  assert.equal(choices.options[0].text,'HD · Vorgabe');
  choices.value='4k';
  one('dialog button.primary').click();
  await wait(10);
  assert.deepEqual(sent,{kind:'movie',id:'tmdb:2',quality:'4k'});
  assert.equal(sent.id,'tmdb:2');
  type('');
  assert.equal(one('.haSection'),null);
  assert.equal(one('dialog'),null);
  console.log('Integrated Jellyfin search and requests OK');
})().catch(e=>{console.error(e); process.exitCode=1;});
