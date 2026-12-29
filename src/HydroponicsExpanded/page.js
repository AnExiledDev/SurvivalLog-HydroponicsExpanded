// The Grow Rack's part of two of the game's windows, run in the root document the game's pages sit in.
//
// - The planting window (PlantPanel.html) gets a row under the seed box: how many plants to sow, with - and +.
// - The details window (PlantingDetails.html) gets arrows in its header to go from crop to crop.
//
// The mod says what to show through window.__slgrowrack: planting({ count, most, size, free }) and
// details({ at, count, info }), or null for a planter that isn't a rack. The buttons answer with slmod|growrack|.
(function () {
  if (window.__slgrowrack) return;

  var PREFIX = 'slmod|growrack|';
  var STYLE_ID = 'sl-growrack-style';
  var HOLD_MS = 400;
  var REPEAT_MS = 90;
  var CSS = [
    '.slgr-row{display:flex;margin-top:10px;align-items:center;justify-content:space-between;gap:12px;padding:8px 12px;border:1px solid var(--border-color);border-radius:6px;background:rgba(0,0,0,.2);flex-shrink:0}',
    '.slgr-words{display:flex;flex-direction:column;min-width:0}',
    '.slgr-name{font-size:13px;font-weight:700;color:var(--text-main,#fff)}',
    '.slgr-note{font-size:11px;color:var(--text-dark);margin-top:2px}',
    '.slgr-set{display:flex;align-items:center;gap:6px;flex-shrink:0}',
    '.slgr-num{min-width:30px;text-align:center;font-size:16px;font-weight:900;color:var(--life-green);font-family:monospace}',
    '.slgr-btn{width:30px;height:30px;display:flex;align-items:center;justify-content:center;border:1px solid var(--border-color);border-radius:5px;background:rgba(0,0,0,.35);color:var(--text-main,#fff);cursor:pointer;padding:0}',
    '.slgr-btn:hover:not(:disabled){border-color:var(--life-green);color:var(--life-green)}',
    '.slgr-btn:disabled{opacity:.35;cursor:default}',
    '.slgr-btn svg{width:14px;height:14px;fill:none;stroke:currentColor;stroke-width:3;stroke-linecap:round;stroke-linejoin:round;pointer-events:none}',
    '.slgr-pager{margin-left:auto;display:flex;align-items:center;gap:8px;flex-shrink:0}',
    '.slgr-at{font-size:12px;font-weight:700;color:var(--text-dark);white-space:nowrap}'
  ].join('\n');
  var MINUS = 'M5 12h14';
  var PLUS = 'M5 12h14M12 5v14';
  var LEFT = 'M15 5l-7 7 7 7';
  var RIGHT = 'M9 5l7 7-7 7';

  var etk = null;
  var sowing = null;
  var details = null;
  var plantPages = null;
  var detailPages = null;
  var noted = {};

  window.__slgrowrack = {
    planting: function (view) {
      sowing = view;
      if (plantPages) plantPages.refresh();
    },
    details: function (view) {
      details = view;
      if (detailPages) detailPages.refresh();
    }
  };

  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(function (api) {
    etk = api;
    plantPages = api.watchPages(/PlantPanel\.html/, guard('plant', drawCount), { everyCheck: true });
    detailPages = api.watchPages(/PlantingDetails\.html/, guard('details', drawPager), { everyCheck: true });
  });

  // One note for each kind of problem, so a page the game has changed doesn't fill the log.
  function diag(kind, error) {
    if (noted[kind]) return;

    noted[kind] = true;
    console.warn('[Hydroponics Expanded] ' + kind + ': ' + (error && error.message || error));
  }

  function guard(kind, draw) {
    return function (doc, frame) {
      try {
        draw(doc, frame);
      } catch (e) {
        diag(kind, e);
      }
    };
  }

  function word(name) {
    var words = window.__slgrowrackWords || {};

    return window.ExiledText.tr.apply(null, [words].concat(Array.prototype.slice.call(arguments)));
  }

  // ===== The planting window =====

  function drawCount(doc) {
    var row = doc.querySelector('.slgr-row');
    var box = doc.querySelector('.plant-system .panel .panel-title + .relative');
    var page = pageOf(doc);

    if (page) relaxSeedRules(page);

    if (!sowing || !box) {
      if (row) row.remove();
      return;
    }

    etk.addStyle(doc, STYLE_ID, CSS);

    if (!row) row = makeRow(doc);
    if (box.nextElementSibling !== row) box.after(row);

    write(row.querySelector('.slgr-name'), word('plants'));
    write(row.querySelector('.slgr-note'), word('uses', sowing.count * sowing.size, sowing.free));
    write(row.querySelector('.slgr-num'), String(sowing.count));
    label(row.querySelector('.slgr-fewer'), word('fewer'), sowing.count <= 1);
    label(row.querySelector('.slgr-more'), word('more'), sowing.count >= sowing.most);
  }

  function makeRow(doc) {
    var row = add(doc, null, 'div', 'slgr-row');
    var words = add(doc, row, 'div', 'slgr-words');
    var set = add(doc, row, 'div', 'slgr-set');

    add(doc, words, 'span', 'slgr-name');
    add(doc, words, 'span', 'slgr-note');
    holdable(doc, button(doc, set, 'slgr-fewer', MINUS), -1);
    add(doc, set, 'span', 'slgr-num');
    holdable(doc, button(doc, set, 'slgr-more', PLUS), 1);

    return row;
  }

  // The page counts on seeds for every free space. On a rack one seed is enough, so its list and its fertilizer count
  // go by that and by the plants picked. What the page had before is used for every other planter.
  function relaxSeedRules(page) {
    var setup = page.setupState;

    if (typeof setup.seedRequiredCount !== 'function' || typeof setup.checkSeedEnv !== 'function' || typeof setup.fertNeedCount !== 'function') {
      diag('the planting window changed', 'seedRequiredCount, checkSeedEnv or fertNeedCount is missing');
      return;
    }

    var rules = page.__slgrowrack;

    if (!rules) {
      var first = { need: setup.seedRequiredCount, available: setup.isSeedFullyAvailable, fert: setup.fertNeedCount, partial: setup.isFertPartial };

      rules = page.__slgrowrack = { shown: '' };
      setup.seedRequiredCount = function (seed) { return sowing ? Math.min(1, first.need(seed)) : first.need(seed); };
      setup.isSeedFullyAvailable = function (seed) {
        if (!sowing) return first.available(seed);

        var env = setup.checkSeedEnv(seed);

        return env.lightOk && env.tempOk && first.need(seed) > 0 && seed.ownedCount > 0;
      };
      setup.fertNeedCount = function () { return sowing ? sowing.count * sowing.size : first.fert(); };
      setup.isFertPartial = function (fert) { return sowing ? !!fert && fert.ownedCount < sowing.count * sowing.size : first.partial(fert); };
    }

    var shown = sowing ? sowing.count + '/' + sowing.size : '';

    if (rules.shown === shown) return;

    rules.shown = shown;
    page.update();
  }

  // The Vue page inside a game window.
  function pageOf(doc) {
    var app = doc.getElementById('app');
    var page = app && app._vnode && app._vnode.component;

    return page && page.setupState ? page : null;
  }

  // Sends the new count on a click, and goes on while the button is held.
  function holdable(doc, el, by) {
    var timer = 0;

    function step() {
      if (!sowing || el.disabled) return stop();

      var count = Math.max(1, Math.min(sowing.most, sowing.count + by));

      if (count === sowing.count) return stop();

      etk.send(PREFIX, 'count|' + count);
      // Drawn at once. The mod's answer comes a frame later and says the same.
      sowing = { count: count, most: sowing.most, size: sowing.size, free: sowing.free };
      drawCount(doc);
    }

    function stop() {
      clearTimeout(timer);
      timer = 0;
    }

    function again() {
      step();
      if (timer) timer = setTimeout(again, REPEAT_MS);
    }

    el.addEventListener('mousedown', function (e) {
      if (e.button !== 0) return;

      stop();
      step();
      timer = setTimeout(again, HOLD_MS);
    });
    el.addEventListener('mouseup', stop);
    el.addEventListener('mouseleave', stop);
  }

  // ===== The details window =====

  function drawPager(doc, frame) {
    var pager = doc.querySelector('.slgr-pager');
    var header = doc.querySelector('.plant-system > div');

    if (!details || !header) {
      if (pager) pager.remove();
      return;
    }

    etk.addStyle(doc, STYLE_ID, CSS);

    if (!pager) {
      pager = add(doc, null, 'div', 'slgr-pager');
      turns(button(doc, pager, 'slgr-last', LEFT), -1);
      add(doc, pager, 'span', 'slgr-at');
      turns(button(doc, pager, 'slgr-next', RIGHT), 1);
    }

    if (pager.parentNode !== header) header.appendChild(pager);

    write(pager.querySelector('.slgr-at'), word('crop', details.at, details.count));
    label(pager.querySelector('.slgr-last'), word('last'), false);
    label(pager.querySelector('.slgr-next'), word('next'), false);

    var info = details.info;

    if (!info) return;

    // The page takes these as if the game had sent them.
    details.info = null;
    frame.contentWindow.postMessage({ type: 'WebUI_PlantingDetails_InfoMsg', data: info.crop }, '*');
    frame.contentWindow.postMessage({ type: 'WebUI_PlantingDetails_AnomalyMsg', data: { anomalies: info.problems } }, '*');
  }

  function turns(el, by) {
    el.addEventListener('click', function (e) {
      e.stopPropagation();
      etk.send(PREFIX, 'details|' + by);
    });
  }

  // ===== Small pieces =====

  function add(doc, parent, tag, name) {
    var el = doc.createElement(tag);

    el.className = name;
    if (parent) parent.appendChild(el);

    return el;
  }

  function button(doc, parent, name, path) {
    var el = add(doc, parent, 'button', 'slgr-btn ' + name);

    el.type = 'button';
    el.innerHTML = '<svg viewBox="0 0 24 24"><path d="' + path + '"/></svg>';

    return el;
  }

  function write(el, text) {
    if (el.textContent !== text) el.textContent = text;
  }

  function label(el, text, isOff) {
    if (el.title !== text) el.title = text;
    if (el.disabled !== isOff) el.disabled = isOff;
  }
})();
