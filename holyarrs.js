(() => {
  'use strict';
  if (document.getElementById('haStyles')) return;

  function element(tag, text, className) {
    const node = document.createElement(tag);
    if (text) node.textContent = text;
    if (className) node.className = className;
    return node;
  }

  const style = element('style', `
    .haLaunch,.haPanel button,.haPanel select,.haPanel input{border:0;border-radius:.55rem;font:inherit;padding:.7rem 1rem;background:#303741;color:#f5f8fa}
    .haLaunch,.haPanel button{cursor:pointer}
    .haLaunch,.haPanel button.primary{background:#00a4dc;color:#071923;font-weight:600}
    .haSection{margin-block:1em 1.5em;min-width:0}
    .haSection[hidden],#searchPage:has(.haSection[data-hits]) .noItemsMessage{display:none!important}
    .haHeading{display:flex;align-items:center;gap:.45em}
    .haHeading h2{margin-right:auto}
    .haArrow{border:none;font:inherit;font-size:1.5em;background:none;color:inherit;cursor:pointer;padding:.2em .5em}
    .haArrow:disabled{opacity:.24;cursor:default}
    .haTrack{display:flex;gap:.85em;overflow-x:auto;scroll-snap-type:x proximity;padding-block:.45em .85em;scrollbar-width:thin}
    .haCard{flex:0 0 clamp(8.5rem,12vw,13rem);min-width:0;text-align:center;scroll-snap-align:start}
    .haArt{position:relative;aspect-ratio:2/3;overflow:hidden;border-radius:.45em;background:linear-gradient(145deg,#294254,#1c213b);display:grid;place-items:center;color:#fff}
    .haArt img{position:absolute;inset:0;width:100%;height:100%;object-fit:cover}
    .haArt span{padding:.5rem;overflow-wrap:anywhere}
    .haArt small{position:absolute;top:.5rem;left:.5rem;background:#101525e6;border-radius:.3rem;padding:.25em .5em}
    .haName{display:block;text-overflow:ellipsis;white-space:nowrap;overflow:hidden;margin:.55em 0 .15em}
    .haYear{opacity:.74;font-size:.88em}
    .haLaunch,.haState{display:block;box-sizing:border-box;width:100%;margin-top:.55em;font-size:.9em;padding:.55em .3em}
    .haState{color:inherit;opacity:.8}
    .haMsg{margin-block:.7em}
    .haMsg:empty,.haTrack:empty{display:none}
    .haArrow:focus-visible{outline:2px solid currentColor}
    @media(max-width:600px){.haArrow{display:none}.haCard{flex-basis:36vw}}
    .haPanel{color-scheme:dark;width:min(42rem,88vw);max-height:80vh;border:1px solid #37414b;background:#14191f;color:white;border-radius:1rem;padding:1.2rem}
    .haPanel::backdrop{background:#000b}
    .haPanel header{display:flex;gap:.65rem;align-items:center;flex-wrap:wrap}
    .haPanel header{justify-content:space-between}
    .haPanel input{min-width:5rem;flex:1}
    .haPanel h2{margin:.35rem 0 .8rem;font-size:1.35rem}
    .haPanel small,.haPanel p{color:#bbcad7;line-height:1.45}
    .haPanel label,.haPanel label>*{display:block;margin:.5rem 0;width:100%;box-sizing:border-box}
    .haPanel button:hover,.haLaunch:hover{filter:brightness(1.2)}
    .haPanel button:disabled{opacity:.55;cursor:wait}
    .haPanel button:focus-visible,.haLaunch:focus-visible{outline:3px solid white}
  `);
  style.id = 'haStyles';
  document.head.append(style);

  function select(pairs) {
    const node = element('select');
    for (const [value, label] of pairs) node.add(new Option(label, value));
    return node;
  }

  function parts(input) {
    const seasons = new Set(), episodes = new Map();
    if (input.trim()) for (const entry of input.split(',')) {
      const match = /^(\d{1,4})(?:x([1-9]\d{0,4}))?$/i.exec(entry.trim());
      if (!match) throw Error('Bitte Staffeln wie 1, 2 oder Folgen wie 3x5 eingeben.');
      const season = Number(match[1]);
      if (!match[2]) seasons.add(season);
      else {
        if (!episodes.has(season)) episodes.set(season, new Set());
        episodes.get(season).add(Number(match[2]));
      }
    }
    return {seasons: [...seasons], episodes: [...episodes].filter(([s]) => !seasons.has(s))
      .map(([season, values]) => ({season, episodes: [...values]}))};
  }

  function connection(client, user) {
    return async function api(route, body, signal) {
      if (client !== window.ApiClient || user !== client.getCurrentUserId() || !client.accessToken())
        throw Error('Die Sitzung hat sich geändert. Bitte öffne die Suche erneut.');
      const response = await fetch(client.getUrl('HolyArrs/' + route), {
        method: body ? 'POST' : 'GET', signal, redirect: 'error', cache: 'no-store',
        headers: {Authorization: 'MediaBrowser Token="' + client.accessToken() + '"', 'Content-Type':'application/json'},
        body: body ? JSON.stringify(body) : undefined
      });
      const data = await response.json().catch(() => null);
      if (!response.ok || !data) throw Error(data?.error || data?.Error || 'Anfrage fehlgeschlagen (HTTP ' + response.status + ').');
      return data;
    }

  }

  function choose(item, type, id, options, button, api) {
    if (document.querySelector('.haPanel')) return;
    const panel = element('dialog', null, 'haPanel');
    panel.setAttribute('aria-label','HolyArrs · ' + item.name);
    const title = element('header'), close = element('button', 'Schließen');
    const results = element('div');
    title.append(element('h2', 'HolyArrs'), close);
    panel.append(title, results);
    document.body.append(panel);
    close.onclick = () => panel.close();
    panel.onclose = () => panel.remove();
    panel.showModal();
    const back = element('button','Abbrechen'), send = element('button','Anfordern','primary');
    const note = element('p', 'HolyArrs-Konto · ' + options.account);
    note.setAttribute('role','status');
    results.replaceChildren(element('h2', item.name + (item.year ? ' (' + item.year + ')' : '')));
    if (item.overview) results.append(element('p',item.overview.slice(0,450)));
    function field(name, control) {
      const label = element('label', name);
      label.append(control);
      results.append(label);
    }
    const qualities = options.qualities?.[type] || [];
    const quality = select(qualities.map((x,index) => {
      const name = x.name || ({standard:'Standard','4k':'4K'}[x.id] || x.id);
      return [x.id, index ? name : name+' · Vorgabe'];
    }));
    if (qualities.length > 1) field('Qualität', quality);
    const range = element('input');
    if (type === 'show') {
      range.placeholder = 'z. B. 1, 2, 3x5';
      field('Staffeln oder Folgen · leer für die gesamte Serie',range);
    }
    results.append(note,back,document.createTextNode(' '),send);
    back.onclick = close.onclick;
    send.onclick = async () => {
      send.disabled = back.disabled = true;
      try {
        const payload = {kind:type,id};
        // Omit the default so HolyArrs resolves the current personal rules.
        if (quality.selectedIndex > 0) payload.quality = quality.value;
        if (type === 'show') Object.assign(payload,parts(range.value));
        note.textContent = 'Anfrage wird gesendet …';
        const result = await api('Ask', payload);
        note.textContent = result.already ? 'Bereits angefordert.' : 'HolyArrs hat die Anfrage erhalten.';
        send.remove();
        button.replaceWith(element('span','Angefordert','haState'));
        back.textContent = 'Fertig';
      } catch (error) {
        note.textContent = error.message;
        send.disabled = false;
      } finally {back.disabled = false;}
    };
  }

  function poster(item, type) {
    const art = element('div', null, 'haArt');
    art.append(element('span', item.name));
    if (item.poster) {
      try {
        const url = new URL(item.poster);
        if (url.protocol === 'https:' && ['image.tmdb.org','static.tvmaze.com','artworks.thetvdb.com'].includes(url.hostname)) {
          const img = element('img');
          img.alt = '';
          img.loading = 'lazy';
          img.referrerPolicy = 'no-referrer';
          img.onerror = () => img.remove();
          if (url.hostname === 'image.tmdb.org') url.pathname = url.pathname.replace('/w500/', '/w342/');
          img.src = url.href;
          art.append(img);
        }
      } catch { /* Keep the title fallback for invalid poster URLs. */ }
    }
    art.append(element('small', type === 'movie' ? 'Film' : 'Serie'));
    return art;
  }

  function card({item, type, id}, options, api) {
    const node = element('article', null, 'haCard');
    const name = element('div', item.name, 'haName');
    name.title = item.name;
    node.append(poster(item,type), name, element('div',String(item.year || '–'),'haYear'));
    const existing = item.title_id || item.owned_on?.length;
    if (item.ask && type === 'show') {
      const badge = element('small','Anfrage offen');
      badge.style.cssText = 'top:auto;bottom:.5rem';
      node.firstChild.append(badge);
    }
    if (!options.qualities?.[type]?.length) {
      node.append(element('span','Keine Qualität freigegeben','haState'));
    } else if (item.ask && type === 'movie') {
      node.append(element('span','Angefordert','haState'));
    } else {
      const button = element('button',existing ? 'Fehlende Folgen' : 'Anfordern','haLaunch');
      button.type = 'button';
      button.setAttribute('aria-label', button.textContent + ' · ' + item.name);
      button.onclick = () => choose(item, type, id, options, button, api);
      node.append(button);
    }
    return node;
  }

  function collect(answers, query) {
    const hits = [], seen = new Set();
    const term = query.toLowerCase();
    answers.forEach((answer,index) => {
      const type = index ? 'show' : 'movie';
      if (answer.status !== 'fulfilled') return;
      const providers = index ? ['tmdb','tvdb','tvmaze','imdb'] : ['tmdb'];
      for (const [rank,item] of (answer.value[type+'s'] || []).entries()) {
        if (!item.name || item.hidden || item.never_add || item.in_library && !index) continue;
        if (!index && (item.title_id || item.owned_on?.length)) continue;
        const provider = providers.find(key => item.ids?.[key]);
        if (!provider) continue;
        const id = provider + ':' + item.ids[provider];
        if (seen.has(type+id)) continue;
        seen.add(type+id);
        const title = item.name.toLowerCase();
        const score = title === term ? 0 : title.startsWith(term) ? 1 : 2;
        hits.push({item, type, id, rank, score});
      }
    });
    return hits.sort((a,b) => a.score-b.score || a.rank-b.rank);
  }

  function makeRow() {
    const section = element('section',null,'haSection verticalSection');
    section.hidden = true;
    section.setAttribute('aria-label','HolyArrs');
    const heading = element('div',null,'haHeading padded-left padded-right');
    const track = element('div',null,'haTrack padded-left padded-right');
    const message = element('div',null,'haMsg padded-left padded-right');
    message.setAttribute('role','status');
    heading.append(element('h2','HolyArrs','sectionTitle sectionTitle-cards'));
    const arrows = [-1,1].map(direction => {
      const arrow = element('button',direction < 0 ? '‹' : '›','haArrow');
      arrow.type = 'button';
      arrow.setAttribute('aria-label',direction < 0 ? 'Zurück' : 'Weitere Treffer');
      arrow.onclick = () => track.scrollBy({left:direction*track.clientWidth*.85,behavior:'smooth'});
      heading.append(arrow);
      return arrow;
    });
    function update() {
      const limit = track.scrollWidth-track.clientWidth;
      arrows.forEach(a => { a.hidden = limit <= 1; });
      arrows[0].disabled = track.scrollLeft <= 1;
      arrows[1].disabled = track.scrollLeft >= limit-1;
    }
    track.onscroll = update;
    const resize = window.ResizeObserver ? new ResizeObserver(update) : null;
    resize?.observe(track);
    section.append(heading,message,track);
    return {section,track,message,update,resize};
  }

  let active;
  function sync() {
    const field = document.getElementById('searchTextInput');
    const input = field?.closest('#searchPage:not(.hide)') ? field : null;
    if (!input && !active) return;
    const client = window.ApiClient;
    const user = client?.getCurrentUserId?.();
    const query = input?.value.trim();
    if (active && active.input === input && active.query === query && active.user === user &&
        active.client === client && active.section.isConnected) return;
    if (active) {
      clearTimeout(active.timer);
      active.cancel.abort();
      active.resize?.disconnect();
      active.section.remove();
      document.querySelector('.haPanel')?.close();
      active = null;
    }
    if (!query || !user || !client.accessToken()) return;
    const fields = input.closest('.searchFields') || input.parentElement;
    const row = {...makeRow(), input, query, user, client, cancel:new AbortController()};
    active = row;
    fields.after(row.section);
    const api = connection(client,user);
    const signal = row.cancel.signal;
    row.timer = setTimeout(async () => {
      try {
        const options = await api('Options',null,signal);
        if (signal.aborted) return;
        if (!options.allowed) throw Error('Für dieses HolyArrs-Konto sind keine Anfragen freigegeben.');
        const answers = await Promise.allSettled(['movie','show'].map(type =>
          api('Search?kind='+type+'&q='+encodeURIComponent(query),null,signal)));
        if (signal.aborted || input.value.trim() !== query || client.getCurrentUserId() !== user) return;
        const hits = collect(answers,query);
        if (!hits.length && answers.every(a => a.status === 'rejected')) throw answers[0].reason;
        if (!hits.length) return;
        row.track.append(...hits.map(hit => card(hit,options,api)));
        row.section.dataset.hits = String(hits.length);
        row.section.hidden = false;
        row.update();
      } catch (error) {
        if (signal.aborted) return;
        row.message.textContent = error.message;
        row.section.hidden = false;
        row.update();
      }
    },500);
  }

  document.addEventListener('input', event => {
    if (event.target.id === 'searchTextInput') sync();
  },true);
  window.addEventListener('hashchange',sync);
  window.addEventListener('pageshow',sync);
  new MutationObserver(sync).observe(document.body,{childList:true,subtree:true,attributes:true,attributeFilter:['class','value']});
  sync();
})();
