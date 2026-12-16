(function () {
  if (window.__satwBridgeLoaded) return;
  window.__satwBridgeLoaded = true;

  function normalizeText(s) {
    return (s || "")
      .replace(/\s+/g, " ")
      .trim()
      .toLowerCase();
  }

  function isVisible(el) {
    if (!el) return false;
    const style = window.getComputedStyle(el);
    if (style.display === "none" || style.visibility === "hidden" || style.opacity === "0") return false;
    const rect = el.getBoundingClientRect();
    return rect.width > 0 && rect.height > 0;
  }

  function hasAccessRestriction() {
    const iframes = document.querySelectorAll("iframe");
    for (let i = 0; i < iframes.length; i++) {
      const src = (iframes[i].getAttribute("src") || "").toLowerCase();
      if (src.includes("recaptcha") || src.includes("hcaptcha") || src.includes("turnstile")) {
        return "Phát hiện cổng xác minh chống bot (CAPTCHA) trên trang — dừng tự động theo quy tắc an toàn.";
      }
    }
    return "";
  }

  function getLabelText(inputEl, container) {
    if (inputEl.id) {
      const lbl = document.querySelector('label[for="' + CSS.escape(inputEl.id) + '"]');
      if (lbl && lbl.innerText) return lbl.innerText.trim();
    }
    const parentLabel = inputEl.closest("label");
    if (parentLabel && parentLabel.innerText) return parentLabel.innerText.trim();
    const aria = inputEl.getAttribute("aria-label") || inputEl.getAttribute("data-value");
    if (aria) return aria.trim();
    if (inputEl.parentElement && inputEl.parentElement.innerText) {
      return inputEl.parentElement.innerText.trim();
    }
    return container ? (container.innerText || "").trim().slice(0, 120) : "";
  }

  function findQuestionBlocks() {
    const selectors = [
      '[role="listitem"]',
      ".que",
      ".question",
      ".question-item",
      ".quiz-question",
      "fieldset"
    ];
    for (let i = 0; i < selectors.length; i++) {
      const found = Array.from(document.querySelectorAll(selectors[i])).filter(function (el) {
        if (!isVisible(el)) return false;
        return el.querySelector('input[type="radio"], input[type="checkbox"], [role="radio"], [role="checkbox"], input[type="text"], textarea, [contenteditable="true"]');
      });
      if (found.length > 0) return found;
    }
    const forms = Array.from(document.querySelectorAll("form")).filter(isVisible);
    return forms.length > 0 ? forms : [document.body];
  }

  function extractQuestionText(block, optionTexts) {
    const heading = block.querySelector('h1, h2, h3, h4, legend, [role="heading"], .qtext, .question-text, .prompt');
    if (heading && heading.innerText && heading.innerText.trim().length > 2) {
      return heading.innerText.trim();
    }
    let full = (block.innerText || "").trim();
    for (let i = 0; i < optionTexts.length; i++) {
      if (optionTexts[i]) full = full.replace(optionTexts[i], "");
    }
    const lines = full.split(/\r?\n/).map(function (l) { return l.trim(); }).filter(Boolean);
    return lines.slice(0, 3).join(" ").slice(0, 400);
  }

  function extractQuestionsFromDom() {
    const blocks = findQuestionBlocks();
    const questions = [];

    blocks.forEach(function (block, idx) {
      const qid = "q" + (idx + 1);
      block.setAttribute("data-satw-qid", qid);

      const radios = Array.from(block.querySelectorAll('input[type="radio"], [role="radio"]')).filter(isVisible);
      const checks = Array.from(block.querySelectorAll('input[type="checkbox"], [role="checkbox"]')).filter(isVisible);
      const texts = Array.from(block.querySelectorAll('input[type="text"], input:not([type]), textarea, [contenteditable="true"]')).filter(function (el) {
        return isVisible(el) && !el.disabled && !el.readOnly;
      });

      const options = [];
      let kind = "ShortText";

      if (radios.length > 0) {
        kind = "SingleChoice";
        radios.forEach(function (el, oIdx) {
          const text = getLabelText(el, block);
          el.setAttribute("data-satw-opt", qid + "_" + oIdx);
          options.push({
            label: String.fromCharCode(65 + (oIdx % 26)),
            text: text,
            selectorHint: '[data-satw-opt="' + qid + "_" + oIdx + '"]'
          });
        });
      } else if (checks.length > 0) {
        kind = "MultipleChoice";
        checks.forEach(function (el, oIdx) {
          const text = getLabelText(el, block);
          el.setAttribute("data-satw-opt", qid + "_" + oIdx);
          options.push({
            label: String.fromCharCode(65 + (oIdx % 26)),
            text: text,
            selectorHint: '[data-satw-opt="' + qid + "_" + oIdx + '"]'
          });
        });
      } else if (texts.length > 0) {
        kind = texts[0].tagName.toLowerCase() === "textarea" ? "Essay" : "ShortText";
        texts[0].setAttribute("data-satw-input", qid);
      } else {
        return;
      }

      const qText = extractQuestionText(block, options.map(function (o) { return o.text; }));
      questions.push({
        questionId: qid,
        questionText: qText || ("Câu " + (idx + 1)),
        kind: kind,
        options: options,
        fieldSelector: '[data-satw-qid="' + qid + '"]'
      });
    });

    const selectedText = (window.getSelection ? window.getSelection().toString() : "").trim();
    return {
      pageTitle: document.title || "",
      pageUrl: window.location.href || "",
      platformId: window.location.hostname || "",
      rawText: selectedText || (document.body ? (document.body.innerText || "").slice(0, 6000) : ""),
      questions: questions
    };
  }

  function setInputValue(el, value) {
    if (el.getAttribute("contenteditable") === "true") {
      el.focus();
      el.innerText = value;
      el.dispatchEvent(new Event("input", { bubbles: true }));
      el.dispatchEvent(new Event("change", { bubbles: true }));
      return true;
    }
    const proto = el.tagName.toLowerCase() === "textarea"
      ? window.HTMLTextAreaElement.prototype
      : window.HTMLInputElement.prototype;
    const setter = Object.getOwnPropertyDescriptor(proto, "value");
    el.focus();
    if (setter && setter.set) {
      setter.set.call(el, value);
    } else {
      el.value = value;
    }
    el.dispatchEvent(new Event("input", { bubbles: true }));
    el.dispatchEvent(new Event("change", { bubbles: true }));
    return true;
  }

  function highlightElement(el) {
    if (!el) return;
    el.style.outline = "2px solid #059669";
    el.style.outlineOffset = "2px";
  }

  function matchAnswerText(optionText, answerText) {
    const a = normalizeText(optionText);
    const b = normalizeText(answerText);
    if (!a || !b) return false;
    return a === b || a.includes(b) || b.includes(a);
  }

  function findSubmitButton() {
    const candidates = Array.from(document.querySelectorAll('button, input[type="submit"], [role="button"]')).filter(isVisible);
    const submitKeywords = ["nộp bài", "nop bai", "submit", "gửi", "gui", "hoàn thành", "hoan thanh", "finish"];
    for (let i = 0; i < candidates.length; i++) {
      const el = candidates[i];
      if (el.disabled) continue;
      if (el.type === "submit") return el;
      const text = normalizeText(el.innerText || el.value || el.getAttribute("aria-label") || "");
      for (let k = 0; k < submitKeywords.length; k++) {
        if (text === submitKeywords[k] || text.includes(submitKeywords[k])) {
          return el;
        }
      }
    }
    return null;
  }

  function applyFillCommand(command) {
    const report = {
      commandId: command.commandId || "",
      filledCount: 0,
      totalCount: (command.items || []).length,
      submitted: false,
      blockedReason: "",
      details: []
    };

    const restriction = hasAccessRestriction();
    if (restriction) {
      report.blockedReason = restriction;
      return report;
    }

    const items = command.items || [];
    for (let i = 0; i < items.length; i++) {
      const item = items[i];
      const answers = item.selectedAnswers || [];
      if (answers.length === 0) continue;

      let block = document.querySelector('[data-satw-qid="' + item.questionId + '"]');
      if (!block) {
        extractQuestionsFromDom();
        block = document.querySelector('[data-satw-qid="' + item.questionId + '"]');
      }
      if (!block) {
        report.details.push(item.questionId + ": Không tìm thấy khối câu hỏi trên trang.");
        continue;
      }

      const choices = Array.from(block.querySelectorAll('input[type="radio"], input[type="checkbox"], [role="radio"], [role="checkbox"]')).filter(isVisible);
      let matched = false;

      if (choices.length > 0) {
        for (let c = 0; c < choices.length; c++) {
          const optText = getLabelText(choices[c], block);
          for (let a = 0; a < answers.length; a++) {
            if (matchAnswerText(optText, answers[a])) {
              choices[c].scrollIntoView({ behavior: "instant", block: "center" });
              choices[c].click();
              highlightElement(choices[c].closest("label") || choices[c]);
              matched = true;
              break;
            }
          }
        }
      } else {
        const inputEl = block.querySelector('[data-satw-input="' + item.questionId + '"]') ||
          block.querySelector('input[type="text"], input:not([type]), textarea, [contenteditable="true"]');
        if (inputEl && isVisible(inputEl)) {
          inputEl.scrollIntoView({ behavior: "instant", block: "center" });
          setInputValue(inputEl, answers.join("; "));
          highlightElement(inputEl);
          matched = true;
        }
      }

      if (matched) {
        report.filledCount++;
        report.details.push(item.questionId + ": Đã điền -> " + answers.join("; "));
      } else {
        report.details.push(item.questionId + ": Không khớp được phần tử để điền (" + answers.join("; ") + ").");
      }
    }

    if (command.allowSubmit === true && command.mode === "Auto" && report.filledCount > 0 && report.filledCount === report.totalCount) {
      const submitBtn = findSubmitButton();
      if (submitBtn) {
        submitBtn.scrollIntoView({ behavior: "instant", block: "center" });
        submitBtn.click();
        report.submitted = true;
        report.details.push("AUTO: Đã bấm nút nộp bài.");
      } else {
        report.blockedReason = "Không tìm thấy nút Nộp bài trên trang.";
      }
    } else if (command.mode === "Manual") {
      report.details.push("MANUAL: Đã điền xong và dừng chờ người dùng kiểm tra, tự nộp bài.");
    }

    return report;
  }

  chrome.runtime.onMessage.addListener(function (msg, sender, sendResponse) {
    if (!msg || !msg.type) return;
    if (msg.type === "SATW_EXTRACT") {
      sendResponse({ ok: true, payload: extractQuestionsFromDom() });
      return true;
    }
    if (msg.type === "SATW_FILL") {
      sendResponse({ ok: true, report: applyFillCommand(msg.command) });
      return true;
    }
  });
})();
