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
    .haLaunch{margin:.6rem auto;display:block}
    .haPanel{color-scheme:dark;width:min(42rem,88vw);max-height:80vh;border:1px solid #37414b;background:#14191f;color:white;border-radius:1rem;padding:1.2rem}
    .haPanel::backdrop{background:#000b}
    .haPanel header,.haPanel form,.haPanel article{display:flex;gap:.65rem;align-items:center;flex-wrap:wrap}
    .haPanel header,.haPanel article{justify-content:space-between}
    .haPanel input{min-width:5rem;flex:1}
    .haPanel h2{margin:.35rem 0 .8rem;font-size:1.35rem}
    .haPanel article{padding:1rem 0;border-top:1px solid #37414b}
    .haPanel article strong{flex:1;min-width:10rem}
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

  function openSearch(initial) {
    const client = window.ApiClient;
    if (!client?.accessToken() || document.querySelector('.haPanel')) return;
    const user = client.getCurrentUserId();
    const panel = element('dialog', null, 'haPanel');
    panel.setAttribute('aria-label', 'HolyArrs');
    const title = element('header'), close = element('button', 'Schließen');
    title.append(element('h2', 'HolyArrs'), close);
    const form = element('form'), query = element('input'), go = element('button', 'Suchen', 'primary');
    query.value = initial;
    query.required = true;
    query.placeholder = 'Titel eingeben';
    query.setAttribute('aria-label', 'Titel');
    const kind = select([['movie','Filme'], ['show','Serien']]);
    kind.setAttribute('aria-label', 'Medientyp');
    form.append(query, kind, go);
    const status = element('p'), results = element('div');
    status.setAttribute('role','status');
    panel.append(title, form, status, results);
    document.body.append(panel);
    panel.showModal();
    close.onclick = () => panel.close();
    panel.onclose = () => panel.remove();

    async function api(route, body) {
      if (client !== window.ApiClient || user !== client.getCurrentUserId() || !client.accessToken())
        throw Error('Die Sitzung hat sich geändert. Bitte öffne die Suche erneut.');
      const response = await fetch(client.getUrl('HolyArrs/' + route), {
        method: body ? 'POST' : 'GET', redirect: 'error', cache: 'no-store',
        headers: {Authorization: 'MediaBrowser Token="' + client.accessToken() + '"', 'Content-Type':'application/json'},
        body: body ? JSON.stringify(body) : undefined
      });
      const data = await response.json().catch(() => null);
      if (!response.ok || !data) throw Error(data?.error || data?.Error || 'Anfrage fehlgeschlagen (HTTP ' + response.status + ').');
      return data;
    }

    function choose(item, type, id, options, button) {
      const list = [...results.childNodes];
      const back = element('button','Zurück'), send = element('button','Anfordern','primary');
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
      const quality = select(qualities.map(x => [x.id,x.name || (x.id === 'standard' ? 'Standard' : x.id)]));
      if (qualities.length) field('Qualität', quality);
      const folders = (options.folders || []).filter(f => f.kind === type && !f.look_only);
      const folder = select([['','Standard von HolyArrs'], ...folders.map(f => [f.id, f.label ? f.label+' · '+f.path : f.path])]);
      if (folders.length) field('Zielordner',folder);
      const range = element('input');
      if (type === 'show') {
        range.placeholder = 'z. B. 1, 2, 3x5';
        field('Staffeln oder Folgen · leer für die gesamte Serie',range);
      }
      results.append(note,back,document.createTextNode(' '),send);
      form.hidden = true;
      form.style.display = 'none';
      status.hidden = true;
      back.onclick = () => {
        form.hidden = status.hidden = false;
        form.style.display = '';
        results.replaceChildren(...list);
      };
      send.onclick = async () => {
        send.disabled = back.disabled = true;
        try {
          const payload = {kind:type,id,quality:quality.value,library_folder_id:Number(folder.value)};
          if (type === 'show') Object.assign(payload,parts(range.value));
          note.textContent = 'Anfrage wird gesendet …';
          const result = await api('Ask', payload);
          note.textContent = result.already ? 'Bereits angefordert.' : 'HolyArrs hat die Anfrage erhalten.';
          send.remove();
          button.replaceWith(element('small','Angefordert'));
        } catch (error) {
          note.textContent = error.message;
          send.disabled = false;
        } finally {back.disabled = false;}
      };
      back.focus();
    }

    form.onsubmit = async event => {
      event.preventDefault();
      if (go.disabled || !query.value.trim()) return;
      const type = kind.value;
      kind.disabled = go.disabled = query.disabled = true;
      results.replaceChildren();
      status.textContent = 'Suche läuft …';
      try {
        const options = await api('Options');
        if (!options.allowed) throw Error('Dieses HolyArrs-Konto darf keine Anfragen stellen.');
        const data = await api('Search?kind='+type+'&q='+encodeURIComponent(query.value.trim()));
        const items = data[type+'s'] || [];
        status.textContent = items.length ? items.length+' Treffer · '+options.account : 'Keine Treffer.';
        for (const item of items) {
          const row = element('article');
          row.append(element('strong',item.name + (item.year ? ' ('+item.year+')' : '')));
          const provider = (type === 'movie' ? ['tmdb'] : ['tmdb','tvdb','tvmaze','imdb']).find(p => item.ids?.[p]);
          const owned = item.title_id || item.owned_on?.length;
          const reason = owned && type === 'movie' ? 'Vorhanden' :
            item.never_add || item.hidden || !provider ? 'Nicht verfügbar' :
            item.ask && type === 'movie' ? 'Bereits angefordert' : '';
          if (reason) row.append(element('small',reason));
          else {
            if (item.ask) row.append(element('small','Anfrage offen'));
            const button = element('button',owned ? 'Fehlende Folgen' : 'Auswählen');
            button.onclick = () => choose(item,type,provider+':'+item.ids[provider],options,button);
            row.append(button);
          }
          results.append(row);
        }
        if (data.attribution) results.append(element('small',data.attribution));
      } catch (error) {status.textContent = error.message;}
      finally {kind.disabled = go.disabled = query.disabled = false;}
    };
    kind.onchange = () => form.requestSubmit();
    if (initial.trim()) form.requestSubmit();
    else query.focus();
  }

  function mount() {
    for (const field of document.querySelectorAll('#searchTextInput, .searchfields-txtSearch')) {
      const container = field.closest('.searchFields') || field.parentElement;
      if (!container || container.querySelector('.haLaunch')) continue;
      const button = element('button','Über HolyArrs anfordern','haLaunch');
      button.type = 'button';
      button.onclick = () => openSearch(field.value);
      container.append(button);
    }
  }
  new MutationObserver(mount).observe(document.body,{childList:true,subtree:true});
  mount();
})();
