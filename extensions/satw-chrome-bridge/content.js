(function () {
  if (window.__satwBridgeLoaded) return;
  window.__satwBridgeLoaded = true;

  // ---------------------------------------------------------------------------
  // SATW 2.1 Chrome Bridge content script (Manifest V3, chạy trong mọi frame).
  // Mục tiêu: đọc câu hỏi/nhãn đáp án chịu được DOM của các LMS phổ biến:
  // - input radio/checkbox bị ẩn bằng CSS nhưng label/option bên cạnh vẫn hiện;
  // - component tự dựng bằng role="radio"/"checkbox" hoặc div/li có class đáp án;
  // - câu hỏi nằm trong iframe / open shadow DOM;
  // - SPA render lại DOM giữa bước đọc câu hỏi và bước điền (luôn quét lại mới,
  //   ưu tiên khớp theo nội dung câu hỏi/đáp án thay vì vị trí A/B/C/D).
  // ---------------------------------------------------------------------------

  var QUESTION_CLASS_HINT = /(^|[\s_-])(question|que|quiz|exam-question|test-question|q-item|problem|fieldset)([\s_-]|$)|question/i;
  var QUESTION_SELECTORS = [
    ".que",
    ".question",
    ".question-item",
    ".quiz-question",
    ".question-container",
    ".question-block",
    ".question-wrapper",
    ".question_box",
    ".question-content",
    ".exam-question",
    ".test-question",
    ".q-item",
    ".quiz-item",
    "[data-question-id]",
    "[data-question]",
    "[data-qid]",
    "fieldset",
    '[role="group"]',
    '[role="radiogroup"]'
  ];
  var QUESTION_SELECTOR = QUESTION_SELECTORS.join(", ");
  var CUSTOM_OPTION_SELECTOR = [
    '[role="radio"]',
    '[role="checkbox"]',
    "[data-option]",
    "[data-answer]",
    "[data-choice]",
    '[class*="answer-item"]',
    '[class*="option-item"]',
    '[class*="choice-item"]',
    '[class*="answer_item"]',
    '[class*="option_item"]',
    '[class*="choice_item"]',
    '[class*="answer-option"]',
    '[class*="choice-option"]',
    ".answer-option",
    ".choice-option",
    ".answers > li",
    ".options > li",
    ".answer-list > li",
    ".option-list > li",
    ".choices > li",
    ".answers label",
    ".options label"
  ].join(", ");
  var SEARCHISH_RE = /(search|t[ìi]m[\s_-]*ki[ếe]m|tim[\s_-]*kiem|login|đ[ăa]ng[\s_-]*nh[ậa]p|dang[\s_-]*nhap|signin|sign[\s_-]*in|password|m[ậa]t[\s_-]*kh[ẩa]u|mat[\s_-]*khau|newsletter|coupon|promo|username|user[\s_-]*name)/i;
  var QUESTION_CUE_RE = /(c[âa]u\s*\d+|\?|h[ỏo]i|b[àa]i\s*t[ậa]p|tr[ìi]nh\s*b[àa]y|gi[ảa]i\s*th[íi]ch|t[íi]nh\s*to[áa]n|cho\s*bi[ếe]t|h[ãa]y\s*vi[ếe]t|vi[ếe]t\s*(c[âa]u|b[àa]i|m[ộo]t)|n[êe]u|ph[âa]n\s*t[íi]ch|ch[ứu]ng\s*minh|so\s*s[áa]nh|đ[áa]p\s*[áa]n|đi[ềe]n\s*v[àa]o|question|your\s+answer|answer\s+the|write\s+(the|a|an|your)|solve|calculate|explain|describe)/i;

  var rootsCache = null;

  function collapse(s) {
    return String(s == null ? "" : s).replace(/\s+/g, " ").trim();
  }

  function normalizeText(s) {
    var t = collapse(s).toLowerCase();
    if (t.normalize) t = t.normalize("NFC");
    return t;
  }

  function normalizeForMatch(s) {
    var t = normalizeText(s);
    t = t.replace(/^\(?[a-d0-9]\)?[\.\):\-]\s+/i, "");
    t = t.replace(/^[“”"'`]+|[“”"'`]+$/g, "");
    t = t.replace(/[.,;:!?]+$/g, "");
    return t.trim();
  }

  function cssEscape(s) {
    if (typeof CSS !== "undefined" && CSS.escape) return CSS.escape(String(s));
    return String(s).replace(/([^\w-])/g, "\\$1");
  }

  function invalidateRoots() {
    rootsCache = null;
  }

  function collectRoots(root) {
    var roots = [root];
    for (var i = 0; i < roots.length; i++) {
      var r = roots[i];
      if (!r || !r.querySelectorAll) continue;
      var all = r.querySelectorAll("*");
      for (var j = 0; j < all.length; j++) {
        var el = all[j];
        if (el && el.shadowRoot) roots.push(el.shadowRoot);
      }
    }
    return roots;
  }

  function getRoots() {
    if (!rootsCache) rootsCache = collectRoots(document);
    return rootsCache;
  }

  function queryAllDeep(selector, root) {
    var roots = (!root || root === document) ? getRoots() : collectRoots(root);
    var out = [];
    for (var i = 0; i < roots.length; i++) {
      var list;
      try {
        list = roots[i].querySelectorAll(selector);
      } catch (e) {
        continue;
      }
      for (var j = 0; j < list.length; j++) {
        if (out.indexOf(list[j]) < 0) out.push(list[j]);
      }
    }
    return out;
  }

  function getParentElementDeep(el) {
    if (!el) return null;
    if (el.parentElement) return el.parentElement;
    var root = el.getRootNode ? el.getRootNode() : null;
    if (root && root.host) return root.host;
    return null;
  }

  function closestDeep(el, selector) {
    var cur = el;
    while (cur && cur.nodeType === 1) {
      try {
        if (cur.matches && cur.matches(selector)) return cur;
      } catch (e) { }
      cur = getParentElementDeep(cur);
    }
    return null;
  }

  function isVisible(el) {
    if (!el || el.nodeType !== 1) return false;
    var style = window.getComputedStyle(el);
    if (!style) return false;
    if (style.display === "none" || style.visibility === "hidden" || style.visibility === "collapse") return false;
    if (parseFloat(style.opacity) === 0) return false;
    var rect = el.getBoundingClientRect();
    return rect.width > 0 && rect.height > 0;
  }

  function isDisabledControl(el) {
    if (!el) return true;
    if (el.disabled) return true;
    if (el.getAttribute("aria-disabled") === "true") return true;
    return false;
  }

  function isInPageChrome(el) {
    var cur = el;
    while (cur && cur.nodeType === 1) {
      var tag = cur.tagName.toLowerCase();
      var role = (cur.getAttribute("role") || "").toLowerCase();
      if (tag === "nav" || tag === "aside" || role === "navigation" || role === "search" || role === "complementary" || role === "banner" || role === "contentinfo") {
        return true;
      }
      if (tag === "header" || tag === "footer") {
        if (!closestDeep(cur, 'form, main, [role="main"], article')) return true;
      }
      cur = getParentElementDeep(cur);
    }
    return false;
  }

  function getAssociatedLabel(el) {
    if (!el) return null;
    if (el.labels && el.labels.length > 0) return el.labels[0];
    if (el.id) {
      var root = el.getRootNode ? el.getRootNode() : document;
      if (root && root.querySelector) {
        try {
          var lbl = root.querySelector('label[for="' + cssEscape(el.id) + '"]');
          if (lbl) return lbl;
        } catch (e) { }
      }
    }
    if (el.closest) return el.closest("label");
    return null;
  }

  function getAriaLabelledText(el) {
    if (!el) return "";
    var ids = el.getAttribute("aria-labelledby");
    if (!ids) return "";
    var parts = [];
    var root = el.getRootNode ? el.getRootNode() : document;
    ids.split(/\s+/).forEach(function (id) {
      var node = root && root.getElementById ? root.getElementById(id) : document.getElementById(id);
      if (node) parts.push(collapse(node.innerText || node.textContent));
    });
    return collapse(parts.join(" "));
  }

  function isBareChoiceLabel(text) {
    return /^[a-d0-9][\.\)\:]?$/i.test(collapse(text));
  }

  function getNativeChoiceText(input, block) {
    var label = getAssociatedLabel(input);
    if (label) {
      var lt = collapse(label.innerText || label.textContent);
      if (lt && !isBareChoiceLabel(lt)) return lt;
    }
    var aria = collapse(input.getAttribute("aria-label"));
    if (aria) return aria;
    var labelledby = getAriaLabelledText(input);
    if (labelledby) return labelledby;

    var directions = [input.nextElementSibling, input.previousElementSibling];
    for (var d = 0; d < directions.length; d++) {
      var sib = directions[d];
      for (var step = 0; sib && step < 3; step++, sib = d === 0 ? sib.nextElementSibling : sib.previousElementSibling) {
        var stag = sib.tagName.toLowerCase();
        if (stag === "input" || stag === "script" || stag === "style") continue;
        var st = collapse(sib.innerText || sib.textContent);
        if (st && st.length <= 600) return st;
      }
    }

    var parent = input.parentElement;
    if (parent && parent !== block && parent !== document.body) {
      var parentInputs = queryAllDeep('input[type="radio"], input[type="checkbox"]', parent);
      if (parentInputs.length <= 1) {
        var pt = collapse(parent.innerText || parent.textContent);
        if (pt && pt.length <= 600) return pt;
      }
    }
    var dataVal = collapse(input.getAttribute("data-value") || input.getAttribute("data-text") || input.getAttribute("data-answer"));
    if (dataVal) return dataVal;
    var value = collapse(input.getAttribute("value"));
    if (value && value.toLowerCase() !== "on") return value;
    return "";
  }

  function getCustomOptionText(el) {
    var own = collapse(el.innerText || el.textContent);
    if (own && own.length <= 900) return own;
    var aria = collapse(el.getAttribute("aria-label"));
    if (aria) return aria;
    var labelledby = getAriaLabelledText(el);
    if (labelledby) return labelledby;
    var dataVal = collapse(el.getAttribute("data-value") || el.getAttribute("data-text") || el.getAttribute("data-answer"));
    if (dataVal) return dataVal;
    var label = getAssociatedLabel(el);
    if (label) return collapse(label.innerText || label.textContent);
    return own;
  }

  function resolveClickable(input, block) {
    var label = getAssociatedLabel(input);
    if (label && isVisible(label)) return label;
    if (isVisible(input)) return input;
    // Input bị ẩn bằng CSS (opacity:0 / display:none) nhưng vỏ option bên cạnh vẫn hiện.
    var p = input.parentElement;
    for (var depth = 0; p && depth < 5 && p !== document.body && p !== document.documentElement; depth++, p = p.parentElement) {
      if (!isVisible(p)) continue;
      var txt = collapse(p.innerText || p.textContent);
      if (!txt || txt.length > 600) continue;
      var siblings = queryAllDeep('input[type="radio"], input[type="checkbox"]', p);
      if (siblings.length === 1) return p;
    }
    return null;
  }

  function countChoiceControlsIn(el) {
    if (!el || !el.querySelectorAll) return 0;
    var count = 0;
    var native = queryAllDeep('input[type="radio"], input[type="checkbox"]', el);
    for (var i = 0; i < native.length; i++) {
      if (!isDisabledControl(native[i])) count++;
    }
    var custom = queryAllDeep('[role="radio"], [role="checkbox"]', el);
    for (var j = 0; j < custom.length; j++) {
      if (custom[j].tagName.toLowerCase() === "input") continue;
      if (!isDisabledControl(custom[j])) count++;
    }
    return count;
  }

  function getVisibleTextInputs(scope) {
    var nodes = queryAllDeep('input[type="text"], input[type="number"], input[type="email"], input[type="tel"], input[type="search"], input:not([type]), textarea, [contenteditable="true"]', scope);
    var out = [];
    for (var i = 0; i < nodes.length; i++) {
      var el = nodes[i];
      if (isDisabledControl(el)) continue;
      if (el.readOnly) continue;
      if (el.getAttribute("contenteditable") === "false") continue;
      if (!isVisible(el)) continue;
      out.push(el);
    }
    return out;
  }

  function isNativeOrRoleOptionElement(el) {
    var tag = el.tagName.toLowerCase();
    if (tag === "input") return el.type === "radio" || el.type === "checkbox";
    return !!el.querySelector && !!el.matches && (el.matches('[role="radio"]') || el.matches('[role="checkbox"]'));
  }

  function getCustomOptionCandidates(scope) {
    var nodes = queryAllDeep(CUSTOM_OPTION_SELECTOR, scope);
    var filtered = [];
    for (var i = 0; i < nodes.length; i++) {
      var el = nodes[i];
      if (!el || el.nodeType !== 1) continue;
      var tag = el.tagName.toLowerCase();
      if (tag === "input" || tag === "script" || tag === "style" || tag === "option") continue;
      if (isDisabledControl(el) || !isVisible(el)) continue;
      if (isInPageChrome(el)) continue;
      // Nếu chính phần tử này là control native/role thì phần đọc control sẽ xử lý,
      // tránh nhân đôi lựa chọn khi phần tử cha cũng khớp selector class.
      filtered.push(el);
    }
    var deepest = filtered.filter(function (x) {
      for (var k = 0; k < filtered.length; k++) {
        if (filtered[k] !== x && x.contains(filtered[k])) return false;
      }
      return true;
    });
    var out = [];
    for (var j = 0; j < deepest.length; j++) {
      if (out.indexOf(deepest[j]) < 0) out.push(deepest[j]);
    }
    return out;
  }

  function countAllControlsIn(el) {
    if (!el || !el.querySelectorAll) return 0;
    return countChoiceControlsIn(el) + getVisibleTextInputs(el).length + getCustomOptionCandidates(el).length;
  }

  function matchesQuestionLike(el) {
    if (!el || !el.tagName) return false;
    var tag = el.tagName.toLowerCase();
    if (tag === "fieldset") return true;
    var role = (el.getAttribute("role") || "").toLowerCase();
    if (role === "group" || role === "radiogroup") return true;
    var cls = "";
    if (el.className && typeof el.className === "string") cls = el.className;
    cls += " " + (el.id || "") + " " + (el.getAttribute("data-testid") || "");
    return QUESTION_CLASS_HINT.test(cls);
  }

  function expandToQuestionContainer(el) {
    var cur = el;
    for (var step = 0; step < 8; step++) {
      var p = cur.parentElement;
      if (!p || p === document.body || p === document.documentElement) break;
      var tag = p.tagName.toLowerCase();
      if (tag === "form" || tag === "main" || tag === "html" || tag === "body") break;
      var chrome = p.querySelector("nav, aside, [role='navigation'], [role='search']");
      if (chrome && !cur.contains(chrome)) break;
      var curControls = countAllControlsIn(cur);
      var parentControls = countAllControlsIn(p);
      if (parentControls > curControls) break; // parent chứa câu hỏi khác
      var pText = collapse(p.innerText || p.textContent);
      if (pText.length > 8000) break;
      if (p.querySelectorAll("a, button").length > 60) break;
      cur = p;
      if (matchesQuestionLike(cur)) break;
    }
    return cur;
  }

  function findMinimalChoiceContainer(controlEl) {
    var cur = controlEl.parentElement;
    var depth = 0;
    while (cur && cur !== document.body && cur !== document.documentElement && depth < 20) {
      if (isVisible(cur) && countChoiceControlsIn(cur) >= 2) return cur;
      cur = cur.parentElement;
      depth++;
    }
    return controlEl.parentElement;
  }

  function uniqueElements(list) {
    var out = [];
    for (var i = 0; i < list.length; i++) {
      if (list[i] && out.indexOf(list[i]) < 0) out.push(list[i]);
    }
    return out;
  }

  function getDocumentOrderPath(node) {
    var path = [];
    var cur = node;
    var guard = 0;
    while (cur && guard < 100) {
      var parent = cur.parentNode;
      if (!parent) break;
      var siblings = parent.children;
      if (siblings) {
        var idx = Array.prototype.indexOf.call(siblings, cur);
        if (idx < 0) idx = 0;
        path.unshift(idx);
      } else {
        path.unshift(0);
      }
      if (parent.nodeType === 11 && parent.host) cur = parent.host;
      else cur = parent;
      guard++;
    }
    return path;
  }

  function sortByDocumentOrder(list) {
    var decorated = list.map(function (el, i) {
      return { el: el, idx: i, path: getDocumentOrderPath(el) };
    });
    decorated.sort(function (a, b) {
      var len = Math.min(a.path.length, b.path.length);
      for (var i = 0; i < len; i++) {
        if (a.path[i] !== b.path[i]) return a.path[i] - b.path[i];
      }
      if (a.path.length !== b.path.length) return a.path.length - b.path.length;
      return a.idx - b.idx;
    });
    return decorated.map(function (d) { return d.el; });
  }

  function blocksOverlap(a, b) {
    if (!a || !b) return false;
    return a === b || a.contains(b) || b.contains(a);
  }

  function addDistinctBlocks(target, candidates) {
    for (var i = 0; i < candidates.length; i++) {
      var cand = candidates[i];
      if (!cand) continue;
      var overlaps = false;
      for (var j = 0; j < target.length; j++) {
        if (blocksOverlap(target[j], cand)) { overlaps = true; break; }
      }
      if (!overlaps) target.push(cand);
    }
  }

  function isSearchLikeInput(el) {
    var meta = [
      el.id || "",
      el.getAttribute("name") || "",
      el.getAttribute("placeholder") || "",
      el.getAttribute("aria-label") || "",
      el.getAttribute("autocomplete") || ""
    ].join(" ");
    return SEARCHISH_RE.test(meta);
  }

  function hasQuestionCueNear(el) {
    var scope = el.parentElement;
    for (var depth = 0; scope && depth < 5; depth++) {
      if (scope === document.body || scope === document.documentElement) break;
      var text = collapse(scope.innerText || scope.textContent);
      if (text && QUESTION_CUE_RE.test(text)) return true;
      if (scope.tagName.toLowerCase() === "form") break;
      scope = scope.parentElement;
    }
    return false;
  }

  function deriveBlocksFromControls() {
    var containers = [];
    var native = queryAllDeep('input[type="radio"], input[type="checkbox"]');
    for (var i = 0; i < native.length; i++) {
      var input = native[i];
      if (isDisabledControl(input)) continue;
      var clickEl = resolveClickable(input, null);
      if (!clickEl) continue;
      var optionWrap = input.closest ? input.closest("label") : null;
      var base = optionWrap || input;
      var group = findMinimalChoiceContainer(base);
      if (group) containers.push(expandToQuestionContainer(group));
    }

    var custom = queryAllDeep('[role="radio"], [role="checkbox"]');
    for (var j = 0; j < custom.length; j++) {
      var cel = custom[j];
      if (cel.tagName.toLowerCase() === "input") continue;
      if (isDisabledControl(cel) || !isVisible(cel)) continue;
      if (isInPageChrome(cel)) continue;
      var cgroup = findMinimalChoiceContainer(cel);
      if (cgroup) containers.push(expandToQuestionContainer(cgroup));
    }

    var textInputs = getVisibleTextInputs(document);
    for (var k = 0; k < textInputs.length; k++) {
      var ti = textInputs[k];
      var inside = false;
      for (var c = 0; c < containers.length; c++) {
        if (containers[c].contains(ti)) { inside = true; break; }
      }
      if (inside) continue;
      if (isInPageChrome(ti) || isSearchLikeInput(ti)) continue;
      var closestQ = closestDeep(ti, QUESTION_SELECTOR);
      if (closestQ && closestQ !== document.body && isVisible(closestQ)) {
        containers.push(expandToQuestionContainer(closestQ));
      } else {
        if (!hasQuestionCueNear(ti)) continue;
        var tcontainer = ti.parentElement;
        for (var s = 0; tcontainer && s < 6; s++) {
          if (tcontainer === document.body || tcontainer === document.documentElement || tcontainer.tagName === "FORM") break;
          if (matchesQuestionLike(tcontainer)) break;
          if (countAllControlsIn(tcontainer) > 1) break;
          tcontainer = tcontainer.parentElement;
        }
        if (tcontainer && tcontainer !== document.body && tcontainer !== document.documentElement && tcontainer.tagName !== "FORM") {
          containers.push(tcontainer);
        }
      }
    }

    containers = uniqueElements(containers).filter(function (el) {
      return el && el.nodeType === 1 && isVisible(el);
    });
    return sortByDocumentOrder(containers);
  }

  function deriveBlocksFromQuestionSelectors() {
    var blocks = [];
    for (var s = 0; s < QUESTION_SELECTORS.length; s++) {
      var found = queryAllDeep(QUESTION_SELECTORS[s]);
      var usable = [];
      for (var i = 0; i < found.length; i++) {
        var el = found[i];
        if (el === document.body || el === document.documentElement) continue;
        if (!isVisible(el) || isInPageChrome(el)) continue;
        var nativeChoices = queryAllDeep('input[type="radio"], input[type="checkbox"]', el);
        var customChoices = queryAllDeep('[role="radio"], [role="checkbox"]', el).filter(function (x) { return x.tagName.toLowerCase() !== "input"; });
        var textInputs = getVisibleTextInputs(el);
        if (nativeChoices.length === 0 && customChoices.length === 0 && textInputs.length === 0) continue;
        // Loại các list-item/option lẻ chỉ chứa 1 lựa chọn.
        if (nativeChoices.length + customChoices.length === 1 && customChoices.length === 0 && textInputs.length === 0) continue;
        usable.push(el);
      }
      if (usable.length > 0) {
        blocks = usable;
        break;
      }
    }
    blocks = blocks.filter(function (el) {
      for (var i = 0; i < blocks.length; i++) {
        if (blocks[i] !== el && el.contains(blocks[i])) return false;
      }
      return true;
    });
    return sortByDocumentOrder(uniqueElements(blocks));
  }

  function deriveBlocksFromCustomOptions() {
    var opts = getCustomOptionCandidates(document);
    if (opts.length < 2) return [];
    var containers = [];
    for (var i = 0; i < opts.length; i++) {
      var opt = opts[i];
      var cur = getParentElementDeep(opt);
      for (var depth = 0; cur && cur !== document.body && cur !== document.documentElement && depth < 25; depth++) {
        var count = 0;
        for (var k = 0; k < opts.length; k++) {
          if (opts[k] === opt || cur.contains(opts[k])) count++;
        }
        if (count >= 2) {
          containers.push(expandToQuestionContainer(cur));
          break;
        }
        cur = getParentElementDeep(cur);
      }
    }
    containers = uniqueElements(containers).filter(function (el) {
      return el && el.nodeType === 1 && isVisible(el);
    });
    return sortByDocumentOrder(containers);
  }

  function clearMarkers() {
    var marked = queryAllDeep("[data-satw-qid], [data-satw-opt], [data-satw-click], [data-satw-input]");
    for (var i = 0; i < marked.length; i++) {
      marked[i].removeAttribute("data-satw-qid");
      marked[i].removeAttribute("data-satw-opt");
      marked[i].removeAttribute("data-satw-click");
      marked[i].removeAttribute("data-satw-input");
    }
  }

  function extractQuestionText(block, optionTexts) {
    var preferredSelectors = [
      ".qtext",
      ".question-text",
      ".question-title",
      ".question__title",
      ".question-prompt",
      ".prompt",
      '[class*="question-text"]',
      '[class*="question_title"]',
      '[class*="question-title"]',
      '[class*="question-prompt"]',
      "[data-question-text]"
    ];
    for (var s = 0; s < preferredSelectors.length; s++) {
      var preferred = queryAllDeep(preferredSelectors[s], block);
      if (preferred.length > 0 && preferred[0] !== block) {
        var pt = collapse(preferred[0].innerText || preferred[0].textContent);
        if (pt.length > 2 && !/^(c[âa]u|question|b[àa]i)\s*\d*[\.\:]?$/i.test(pt)) return pt.slice(0, 600);
      }
    }

    var optionNorms = [];
    for (var o = 0; o < optionTexts.length; o++) {
      var on = normalizeForMatch(optionTexts[o]);
      if (on) optionNorms.push(on);
    }
    var raw = (block.innerText || block.textContent || "").replace(/\r/g, "");
    var lines = raw.split(/\n+/).map(function (l) { return l.trim(); }).filter(Boolean);
    var kept = [];
    for (var i = 0; i < lines.length; i++) {
      var line = lines[i];
      if (/^(n[ộo]p\s+b[àa]i|submit|g[ửu]i\s+b[àa]i|ki[ểe]m\s+tra|l[ưu]|quay\s+l[ạa]i|tr[ưu][ớo]c|ti[ếe]p(\s+b[àa]i)?|previous|next)$/i.test(normalizeText(line))) continue;
      var norm = normalizeForMatch(line);
      var isOptionLine = false;
      if (norm) {
        for (var n = 0; n < optionNorms.length; n++) {
          if (norm === optionNorms[n]) { isOptionLine = true; break; }
        }
      }
      if (!isOptionLine) kept.push(line);
    }
    var joined = collapse(kept.join(" "));
    if (joined) return joined.slice(0, 600);

    var full = collapse(raw);
    for (var j = 0; j < optionTexts.length; j++) {
      var ot = collapse(optionTexts[j]);
      if (ot && full.indexOf(ot) >= 0) full = full.replace(ot, " ");
    }
    return collapse(full).slice(0, 600);
  }

  function labelForIndex(idx) {
    if (idx < 26) return String.fromCharCode(65 + idx);
    return String(idx + 1);
  }

  function collectModelsForBlock(block, qid) {
    var native = queryAllDeep('input[type="radio"], input[type="checkbox"]', block);
    var nativeRadios = [];
    var nativeChecks = [];
    for (var i = 0; i < native.length; i++) {
      var input = native[i];
      if (isDisabledControl(input)) continue;
      var clickEl = resolveClickable(input, block);
      if (!clickEl) continue;
      var item = { input: input, clickEl: clickEl, text: getNativeChoiceText(input, block) };
      if (input.type === "checkbox") nativeChecks.push(item);
      else nativeRadios.push(item);
    }

    var roleNodes = queryAllDeep('[role="radio"], [role="checkbox"]', block);
    var roleRadios = [];
    var roleChecks = [];
    for (var j = 0; j < roleNodes.length; j++) {
      var rn = roleNodes[j];
      if (rn.tagName.toLowerCase() === "input") continue;
      if (isDisabledControl(rn) || !isVisible(rn)) continue;
      var role = (rn.getAttribute("role") || "").toLowerCase();
      var ropt = { input: null, clickEl: rn, text: getCustomOptionText(rn) };
      if (role === "checkbox") roleChecks.push(ropt);
      else roleRadios.push(ropt);
    }

    var model = {
      block: block,
      questionId: qid,
      questionText: "",
      kind: "ShortText",
      options: [],
      textInput: null
    };

    var chosen = [];
    if (nativeRadios.length > 0) {
      model.kind = "SingleChoice";
      chosen = nativeRadios;
    } else if (nativeChecks.length > 0) {
      model.kind = "MultipleChoice";
      chosen = nativeChecks;
    } else if (roleRadios.length > 0) {
      model.kind = "SingleChoice";
      chosen = roleRadios;
    } else if (roleChecks.length > 0) {
      model.kind = "MultipleChoice";
      chosen = roleChecks;
    } else {
      // Fallback cho component tự dựng không có input/role (div/li class option/answer/choice).
      var customNodes = getCustomOptionCandidates(block); // đã lọc deepest + visible
      if (customNodes.length >= 2) {
        model.kind = "SingleChoice";
        chosen = customNodes.map(function (x) {
          return { input: null, clickEl: x, text: getCustomOptionText(x) };
        });
      }
    }

    if (chosen.length > 0) {
      var optTexts = [];
      for (var o = 0; o < chosen.length; o++) {
        var opt = chosen[o];
        var text = opt.text || ("Lựa chọn " + (o + 1));
        optTexts.push(text);
        opt.clickEl.setAttribute("data-satw-click", qid + "_" + o);
        opt.clickEl.setAttribute("data-satw-opt", qid + "_" + o);
        if (opt.input) opt.input.setAttribute("data-satw-opt", qid + "_" + o);
        model.options.push({
          label: labelForIndex(o),
          text: text,
          clickEl: opt.clickEl,
          input: opt.input
        });
      }
      model.questionText = extractQuestionText(block, optTexts) || ("Câu " + qid);
      return model;
    }

    var textInputs = getVisibleTextInputs(block);
    if (textInputs.length > 0) {
      var ti = textInputs[0];
      model.kind = ti.tagName.toLowerCase() === "textarea" || ti.getAttribute("contenteditable") === "true" ? "Essay" : "ShortText";
      model.textInput = ti;
      ti.setAttribute("data-satw-input", qid);
      model.questionText = extractQuestionText(block, []) || ("Câu " + qid);
      return model;
    }

    return null;
  }

  function scanQuestions() {
    invalidateRoots();
    clearMarkers();

    var blocks = [];
    addDistinctBlocks(blocks, deriveBlocksFromControls());
    addDistinctBlocks(blocks, deriveBlocksFromQuestionSelectors());
    addDistinctBlocks(blocks, deriveBlocksFromCustomOptions());

    blocks = sortByDocumentOrder(uniqueElements(blocks)).filter(function (el) {
      return el && el.nodeType === 1 && el !== document.body && el !== document.documentElement && isVisible(el);
    });

    var models = [];
    for (var b = 0; b < blocks.length; b++) {
      var block = blocks[b];
      var qid = "q" + (models.length + 1);
      block.setAttribute("data-satw-qid", qid);
      var model = collectModelsForBlock(block, qid);
      if (model) {
        models.push(model);
      } else {
        block.removeAttribute("data-satw-qid");
      }
    }
    return models;
  }

  function serializeCapture() {
    var models = scanQuestions();
    var selectedText = "";
    try {
      selectedText = window.getSelection ? window.getSelection().toString().trim() : "";
    } catch (e) { }
    var questions = models.map(function (m) {
      return {
        questionId: m.questionId,
        questionText: m.questionText,
        kind: m.kind,
        options: m.options.map(function (o, oi) {
          return { label: o.label, text: o.text, selectorHint: '[data-satw-opt="' + (m.questionId + "_" + oi) + '"]' };
        }),
        fieldSelector: '[data-satw-qid="' + m.questionId + '"]'
      };
    });
    var bodyText = document.body ? (document.body.innerText || document.body.textContent || "") : "";
    return {
      pageTitle: document.title || "",
      pageUrl: window.location.href || "",
      platformId: window.location.hostname || "",
      rawText: selectedText || bodyText.slice(0, 6000),
      questions: questions,
      accessRestriction: hasAccessRestriction()
    };
  }

  function setInputValue(el, value) {
    var tag = el.tagName.toLowerCase();
    if (tag !== "input" && tag !== "textarea") {
      el.focus();
      if (typeof el.innerText === "string") el.innerText = value;
      else el.textContent = value;
      el.dispatchEvent(new Event("input", { bubbles: true }));
      el.dispatchEvent(new Event("change", { bubbles: true }));
      return true;
    }
    var proto = tag === "textarea"
      ? window.HTMLTextAreaElement.prototype
      : window.HTMLInputElement.prototype;
    var setter = Object.getOwnPropertyDescriptor(proto, "value");
    el.focus();
    if (setter && setter.set) setter.set.call(el, value);
    else el.value = value;
    el.dispatchEvent(new Event("input", { bubbles: true }));
    el.dispatchEvent(new Event("change", { bubbles: true }));
    return true;
  }

  function highlightElement(el) {
    if (!el) return;
    try {
      el.style.outline = "2px solid #059669";
      el.style.outlineOffset = "2px";
    } catch (e) { }
  }

  function questionTextMatchLevel(a, b) {
    var x = normalizeText(a);
    var y = normalizeText(b);
    if (!x || !y) return 0;
    if (x === y) return 3;
    if (Math.min(x.length, y.length) >= 12 && (x.indexOf(y) >= 0 || y.indexOf(x) >= 0)) return 2;
    return 0;
  }

  function answerMatchScore(optionText, answerText) {
    var a = normalizeForMatch(optionText);
    var b = normalizeForMatch(answerText);
    if (!a || !b) return 0;
    if (a === b) return 1000;
    if (a.length >= 4 && b.length >= 4 && (a.indexOf(b) >= 0 || b.indexOf(a) >= 0)) {
      return 100 + Math.min(a.length, b.length);
    }
    return 0;
  }

  function readAriaChecked(el) {
    if (!el || !el.getAttribute) return null;
    var v = el.getAttribute("aria-checked");
    if (v === "true") return true;
    if (v === "false") return false;
    return null;
  }

  function selectChoice(opt) {
    if (opt.input) {
      var input = opt.input;
      if (input.checked) return true;
      try { opt.clickEl.click(); } catch (e) { }
      if (!input.checked && opt.clickEl !== input) {
        try { input.click(); } catch (e2) { }
      }
      if (!input.checked) {
        try {
          input.checked = true;
          input.dispatchEvent(new Event("input", { bubbles: true }));
          input.dispatchEvent(new Event("change", { bubbles: true }));
        } catch (e3) { }
      }
      return !!input.checked;
    }
    var state = readAriaChecked(opt.clickEl);
    if (state === true) return true;
    try {
      opt.clickEl.click();
      return true;
    } catch (e4) {
      return false;
    }
  }

  function unselectChoice(opt) {
    if (opt.input) {
      var input = opt.input;
      if (!input.checked) return;
      try { opt.clickEl.click(); } catch (e) { }
      if (input.checked && opt.clickEl !== input) {
        try { input.click(); } catch (e2) { }
      }
      if (input.checked) {
        try {
          input.checked = false;
          input.dispatchEvent(new Event("input", { bubbles: true }));
          input.dispatchEvent(new Event("change", { bubbles: true }));
        } catch (e3) { }
      }
      return;
    }
    var state = readAriaChecked(opt.clickEl);
    if (state === true) {
      try { opt.clickEl.click(); } catch (e4) { }
    }
  }

  function findSubmitButton() {
    var candidates = queryAllDeep('button, input[type="submit"], input[type="button"], [role="button"], a.button, a.btn');
    var submitRe = /^(n[ộo]p(\s+b[àa]i)?(\s+thi)?|g[ửu]i\s+b[àa]i(\s+thi)?|g[ửu]i\s+[đd][áa]p\s+[áa]n|g[ửu]i\s+c[âa]u\s+tr[ảa]\s+l[ờo]i|ho[àa]n\s+th[àa]nh(\s+b[àa]i)?|k[ếe]t\s+th[úu]c(\s+b[àa]i)?(\s+thi)?|submit(\s+(quiz|test|answers|assignment))?|finish(\s+(quiz|test))?)$/i;
    var best = null;
    var bestScore = -1;
    for (var i = 0; i < candidates.length; i++) {
      var el = candidates[i];
      if (!isVisible(el) || isDisabledControl(el) || isInPageChrome(el)) continue;
      var tag = el.tagName.toLowerCase();
      var text = normalizeText(el.innerText || el.value || el.getAttribute("aria-label") || "");
      text = text.replace(/[»›→>…\.!]+$/g, "").trim();
      if (!text || !submitRe.test(text)) continue;
      var score = 10;
      var form = closestDeep(el, "form");
      if (form && countAllControlsIn(form) > 0) score += 20;
      if (/n[ộo]p|nop|submit/.test(text)) score += 10;
      if (tag === "button" || (tag === "input" && (el.type === "submit" || el.type === "button"))) score += 2;
      if (score >= bestScore) { best = el; bestScore = score; }
    }
    return best;
  }

  function applyFillCommand(command) {
    var report = {
      commandId: (command && command.commandId) || "",
      filledCount: 0,
      totalCount: (command && command.items ? command.items.length : 0),
      submitted: false,
      blockedReason: "",
      details: []
    };

    var restriction = hasAccessRestriction();
    if (restriction) {
      report.blockedReason = restriction;
      return report;
    }

    // Luôn quét lại DOM mới nhất: các SPA có thể đã render lại sau bước đọc câu hỏi.
    var models = scanQuestions();
    var items = (command && command.items) || [];
    for (var i = 0; i < items.length; i++) {
      var item = items[i] || {};
      var answers = item.selectedAnswers || [];
      if (answers.length === 0) continue;

      var model = null;
      var bestScore = -1;
      var wanted = item.questionText || "";
      for (var m = 0; m < models.length; m++) {
        var score = 0;
        if (wanted) score += questionTextMatchLevel(models[m].questionText, wanted) * 10;
        if (item.questionId && models[m].questionId === item.questionId) score += 5;
        if (score > bestScore && score > 0) { bestScore = score; model = models[m]; }
      }
      if (!model) {
        report.details.push((item.questionId || ("#" + (i + 1))) + ": Không tìm thấy khối câu hỏi trên trang.");
        continue;
      }

      var matched = false;
      if (model.options && model.options.length > 0) {
        var chosenMap = {};
        if (model.kind === "MultipleChoice") {
          for (var a = 0; a < answers.length; a++) {
            var bestIdx = -1;
            var bestAnsScore = 0;
            for (var o = 0; o < model.options.length; o++) {
              var s = answerMatchScore(model.options[o].text, answers[a]);
              if (s > bestAnsScore) { bestAnsScore = s; bestIdx = o; }
            }
            if (bestIdx >= 0) chosenMap[bestIdx] = true;
          }
        } else {
          var bestSingle = -1;
          var bestSingleScore = 0;
          for (var o2 = 0; o2 < model.options.length; o2++) {
            for (var a2 = 0; a2 < answers.length; a2++) {
              var s2 = answerMatchScore(model.options[o2].text, answers[a2]);
              if (s2 > bestSingleScore) { bestSingleScore = s2; bestSingle = o2; }
            }
          }
          if (bestSingle >= 0) chosenMap[bestSingle] = true;
        }

        if (model.kind === "MultipleChoice") {
          for (var u = 0; u < model.options.length; u++) {
            if (!chosenMap[u]) unselectChoice(model.options[u]);
          }
        }

        for (var ci = 0; ci < model.options.length; ci++) {
          if (!chosenMap[ci]) continue;
          var chosen = model.options[ci];
          try {
            chosen.clickEl.scrollIntoView({ behavior: "instant", block: "center" });
          } catch (e) { }
          if (selectChoice(chosen)) {
            highlightElement(chosen.clickEl.closest ? (chosen.clickEl.closest("label") || chosen.clickEl) : chosen.clickEl);
            matched = true;
          }
        }
      } else if (model.textInput) {
        try {
          model.textInput.scrollIntoView({ behavior: "instant", block: "center" });
        } catch (e4) { }
        try {
          setInputValue(model.textInput, answers.join("; "));
          highlightElement(model.textInput);
          matched = true;
        } catch (e5) { }
      }

      if (matched) {
        report.filledCount++;
        report.details.push((item.questionId || ("#" + (i + 1))) + ": Đã điền -> " + answers.join("; "));
      } else {
        report.details.push((item.questionId || ("#" + (i + 1))) + ": Không khớp được phần tử để điền (" + answers.join("; ") + ").");
      }
    }

    if (command && command.allowSubmit === true && command.mode === "Auto" && report.filledCount > 0 && report.filledCount === report.totalCount) {
      var submitBtn = findSubmitButton();
      if (submitBtn) {
        try {
          submitBtn.scrollIntoView({ behavior: "instant", block: "center" });
          submitBtn.click();
          report.submitted = true;
          report.details.push("AUTO: Đã bấm nút nộp bài.");
        } catch (e6) {
          report.blockedReason = "Không bấm được nút Nộp bài: " + e6.message;
        }
      } else {
        report.blockedReason = "Không tìm thấy nút Nộp bài trên trang.";
      }
    } else if (command && command.mode === "Manual") {
      report.details.push("MANUAL: Đã điền xong và dừng chờ người dùng kiểm tra, tự nộp bài.");
    }

    return report;
  }

  function isCaptchaHintText(text) {
    return /recaptcha|hcaptcha|turnstile|challenges\.cloudflare\.com|cf-chl/.test(String(text || "").toLowerCase());
  }

  function isBadgeCaptcha(el) {
    var cur = el;
    for (var d = 0; cur && cur.nodeType === 1 && d < 5; d++) {
      var cls = typeof cur.className === "string"
        ? cur.className
        : ((cur.getAttribute && cur.getAttribute("class")) || "");
      var id = cur.id || "";
      if (/grecaptcha-badge|hcaptcha-badge|captcha-badge/i.test(cls + " " + id)) return true;
      cur = getParentElementDeep(cur);
    }
    return false;
  }

  function isInvisibleCaptchaConfig(el) {
    var cur = el;
    for (var d = 0; cur && cur.nodeType === 1 && d < 6; d++) {
      var size = (cur.getAttribute && cur.getAttribute("data-size") || "").toLowerCase();
      var appearance = (cur.getAttribute && cur.getAttribute("data-appearance") || "").toLowerCase();
      if (size === "invisible" || appearance === "invisible" || appearance === "interaction-only") return true;
      cur = getParentElementDeep(cur);
    }
    return false;
  }

  function isMeaningfulVisible(el, minW, minH) {
    if (!isVisible(el)) return false;
    var rect = el.getBoundingClientRect();
    return rect.width >= minW && rect.height >= minH;
  }

  function hasAccessRestriction() {
    invalidateRoots();
    var frames = queryAllDeep("iframe");
    for (var i = 0; i < frames.length; i++) {
      var fr = frames[i];
      var src = (fr.getAttribute("src") || "").toLowerCase();
      var hint = src + " " + normalizeText(fr.getAttribute("title") || "") + " " + normalizeText(fr.getAttribute("name") || "") + " " + normalizeText(fr.id || "");
      if (!isCaptchaHintText(hint)) continue;
      // reCAPTCHA v3 / invisible / hộp badge chỉ chạy nền, không phải cổng xác minh
      // người dùng phải bấm — bỏ qua để không chặn nhầm mọi trang có gắn reCAPTCHA.
      if (isBadgeCaptcha(fr) || isInvisibleCaptchaConfig(fr)) continue;
      if (/(?:[?&#]|^)size=invisible(?:&|#|$)/i.test(src)) continue;
      if (!isMeaningfulVisible(fr, 40, 30)) continue;
      return "Phát hiện cổng xác minh chống bot (CAPTCHA) trên trang — dừng tự động theo quy tắc an toàn.";
    }
    var widgets = queryAllDeep(".g-recaptcha, .h-captcha, .cf-turnstile, [data-sitekey]");
    for (var j = 0; j < widgets.length; j++) {
      var w = widgets[j];
      if (isBadgeCaptcha(w) || isInvisibleCaptchaConfig(w)) continue;
      if (!isMeaningfulVisible(w, 30, 20)) continue;
      return "Phát hiện cổng xác minh chống bot (CAPTCHA) trên trang — dừng tự động theo quy tắc an toàn.";
    }
    return "";
  }

  // Giao diện gọi trực tiếp từ popup (chrome.scripting.executeScript trong isolated world).
  window.__satwBridge = {
    extract: serializeCapture,
    fill: applyFillCommand
  };

  // Tương thích ngược nếu popup gửi message trực tiếp cho frame.
  if (typeof chrome !== "undefined" && chrome.runtime && chrome.runtime.onMessage) {
    chrome.runtime.onMessage.addListener(function (msg, sender, sendResponse) {
      if (!msg || !msg.type) return;
      if (msg.type === "SATW_EXTRACT") {
        sendResponse({ ok: true, payload: serializeCapture() });
        return true;
      }
      if (msg.type === "SATW_FILL") {
        sendResponse({ ok: true, report: applyFillCommand(msg.command) });
        return true;
      }
    });
  }
})();
