(function () {
  const baseUrlEl = document.getElementById("baseUrl");
  const tokenEl = document.getElementById("token");
  const statusEl = document.getElementById("status");

  function setStatus(msg) {
    statusEl.textContent = msg;
  }

  function saveConfig() {
    chrome.storage.local.set({
      satwBaseUrl: baseUrlEl.value.trim(),
      satwToken: tokenEl.value.trim()
    });
  }

  chrome.storage.local.get(["satwBaseUrl", "satwToken"], function (data) {
    if (data.satwBaseUrl) baseUrlEl.value = data.satwBaseUrl;
    if (data.satwToken) tokenEl.value = data.satwToken;
  });

  baseUrlEl.addEventListener("change", saveConfig);
  tokenEl.addEventListener("change", saveConfig);

  function getActiveTab() {
    return new Promise(function (resolve, reject) {
      chrome.tabs.query({ active: true, currentWindow: true }, function (tabs) {
        if (!tabs || !tabs.length) {
          reject(new Error("Không tìm thấy tab đang mở."));
          return;
        }
        resolve(tabs[0]);
      });
    });
  }

  async function ensureContentInjected(tabId) {
    try {
      await chrome.scripting.executeScript({
        target: { tabId: tabId, allFrames: true },
        files: ["content.js"]
      });
    } catch (e) {
      try {
        await chrome.scripting.executeScript({
          target: { tabId: tabId },
          files: ["content.js"]
        });
      } catch (_) { }
    }
  }

  async function extractFrames(tabId) {
    await ensureContentInjected(tabId);
    const extractFn = function () {
      return (typeof window.__satwBridge !== "undefined" && window.__satwBridge)
        ? window.__satwBridge.extract()
        : null;
    };
    let results = [];
    try {
      results = await chrome.scripting.executeScript({
        target: { tabId: tabId, allFrames: true },
        func: extractFn
      });
    } catch (e) {
      results = await chrome.scripting.executeScript({
        target: { tabId: tabId },
        func: extractFn
      });
    }
    results = (results || []).filter(function (r) {
      return r && r.result && typeof r.result === "object";
    });
    results.sort(function (a, b) {
      return (a.frameId || 0) - (b.frameId || 0);
    });
    return results;
  }

  function findAccessRestriction(frameResults) {
    for (var i = 0; i < frameResults.length; i++) {
      var p = frameResults[i].result;
      if (p && p.accessRestriction) return p.accessRestriction;
    }
    return "";
  }

  function mergeFrameCaptures(frameResults) {
    var top = null;
    var quiz = null;
    var longest = null;
    var questions = [];

    for (var i = 0; i < frameResults.length; i++) {
      var fr = frameResults[i];
      var p = fr.result;
      if (!p) continue;
      if (fr.frameId === 0 || !top) {
        if (fr.frameId === 0 || top === null) top = p;
      }
      if (!longest || (p.rawText || "").length > (longest.rawText || "").length) longest = p;
      if (p.questions && p.questions.length > 0) {
        if (!quiz) quiz = p;
        for (var q = 0; q < p.questions.length; q++) {
          var item = p.questions[q];
          var gid = "q" + (questions.length + 1);
          var options = [];
          for (var o = 0; o < (item.options || []).length; o++) {
            options.push({
              label: item.options[o].label,
              text: item.options[o].text,
              selectorHint: item.options[o].selectorHint
            });
          }
          questions.push({
            questionId: gid,
            questionText: item.questionText || "",
            kind: item.kind || "SingleChoice",
            options: options,
            fieldSelector: '[data-satw-qid="' + gid + '"]'
          });
        }
      }
    }

    top = top || {};
    var source = quiz || longest || top;
    return {
      pageTitle: top.pageTitle || source.pageTitle || "",
      pageUrl: top.pageUrl || source.pageUrl || "",
      platformId: source.platformId || top.platformId || "",
      rawText: (longest ? longest.rawText : top.rawText) || "",
      questions: questions
    };
  }

  function normalizeLoose(s) {
    return String(s || "").replace(/\s+/g, " ").trim().toLowerCase();
  }

  function questionTextMatchLevel(a, b) {
    var x = normalizeLoose(a);
    var y = normalizeLoose(b);
    if (!x || !y) return 0;
    if (x === y) return 3;
    if (Math.min(x.length, y.length) >= 12 && (x.indexOf(y) >= 0 || y.indexOf(x) >= 0)) return 2;
    return 0;
  }

  async function performFill(tabId, command) {
    var originalItems = (command && command.items) || [];
    var report = {
      commandId: (command && command.commandId) || "",
      filledCount: 0,
      totalCount: originalItems.length,
      submitted: false,
      blockedReason: "",
      details: []
    };
    if (originalItems.length === 0) return report;

    var frames = await extractFrames(tabId);
    var restriction = findAccessRestriction(frames);
    if (restriction) {
      report.blockedReason = restriction;
      report.details.push("Đã dừng trước khi điền do phát hiện CAPTCHA/xác minh trên trang.");
      return report;
    }

    var ranges = [];
    var allQuestions = [];
    var cursor = 0;
    for (var f = 0; f < frames.length; f++) {
      var fr = frames[f];
      var qs = fr.result && fr.result.questions ? fr.result.questions : [];
      if (qs.length > 0) {
        ranges.push({
          frameId: fr.frameId,
          start: cursor,
          count: qs.length,
          questions: qs
        });
        for (var qi = 0; qi < qs.length; qi++) {
          allQuestions.push({
            frameId: fr.frameId,
            globalIndex: cursor + qi,
            localIndex: qi,
            localQuestion: qs[qi],
            questionText: qs[qi].questionText || ""
          });
        }
        cursor += qs.length;
      }
    }

    if (cursor === 0) {
      report.details.push("Không tìm thấy câu hỏi nào trên trang để điền. Hãy chắc chắn trang bài tập đã tải xong, không bị lớp cảnh báo che và Extension có quyền đọc trang (kể cả iframe).");
      return report;
    }

    var totalQuestions = cursor;
    var perFrame = {};
    var unmapped = [];

    for (var idx = 0; idx < originalItems.length; idx++) {
      var item = originalItems[idx];
      var answers = item.selectedAnswers || [];
      if (answers.length === 0) continue;

      var globalIdx = -1;
      var m = /^q(\d+)$/i.exec(String(item.questionId || ""));
      var qidIdx = m ? (parseInt(m[1], 10) - 1) : -1;
      var hasWantedText = !!normalizeLoose(item.questionText);

      // 1) Nếu qid còn hợp lệ và nội dung câu hỏi khớp (hoặc không có text), dùng qid.
      if (qidIdx >= 0 && qidIdx < allQuestions.length) {
        if (!hasWantedText || questionTextMatchLevel(allQuestions[qidIdx].questionText, item.questionText) > 0) {
          globalIdx = qidIdx;
        }
      }
      // 2) Ưu tiên khớp theo nội dung câu hỏi nếu DOM đã đổi thứ tự/đánh số.
      if (globalIdx < 0 && hasWantedText) {
        var best = -1;
        var bestLevel = 0;
        for (var qq = 0; qq < allQuestions.length; qq++) {
          var level = questionTextMatchLevel(allQuestions[qq].questionText, item.questionText);
          if (level > bestLevel) {
            bestLevel = level;
            best = qq;
            if (level === 3) break;
          }
        }
        if (best >= 0) globalIdx = best;
      }
      // 3) Fallback theo vị trí qid nếu không khớp được text (nội dung đáp án vẫn được
      //    đối chiếu theo text ở content.js nên không điền bừa theo A/B/C/D).
      if (globalIdx < 0 && qidIdx >= 0 && qidIdx < allQuestions.length) {
        globalIdx = qidIdx;
      }

      if (globalIdx < 0 || globalIdx >= totalQuestions) {
        unmapped.push(item.questionId || ("#" + (idx + 1)));
        continue;
      }

      var target = allQuestions[globalIdx];
      var range = null;
      for (var rr = 0; rr < ranges.length; rr++) {
        if (target.frameId === ranges[rr].frameId && globalIdx >= ranges[rr].start && globalIdx < ranges[rr].start + ranges[rr].count) {
          range = ranges[rr];
          break;
        }
      }
      if (!range) {
        unmapped.push(item.questionId || ("#" + (idx + 1)));
        continue;
      }

      var localIndex = globalIdx - range.start;
      var localQuestion = range.questions[localIndex];
      var localItem = {
        questionId: localQuestion ? localQuestion.questionId : ("q" + (localIndex + 1)),
        questionText: item.questionText || "",
        selectedAnswers: answers.slice(),
        explanation: item.explanation || ""
      };
      if (!perFrame[range.frameId]) perFrame[range.frameId] = [];
      perFrame[range.frameId].push(localItem);
    }

    if (unmapped.length > 0) {
      report.details.push("Không xác định được vị trí câu hỏi cho: " + unmapped.join(", "));
    }

    var frameIds = Object.keys(perFrame);
    if (frameIds.length === 0) {
      report.details.push("Không ánh xạ được câu hỏi nào vào DOM hiện tại.");
      return report;
    }
    if (frameIds.length > 1) {
      report.details.push("Câu hỏi nằm trên " + frameIds.length + " khung (iframe) — đã chặn tự nộp để an toàn.");
    }

    for (var fi = 0; fi < frameIds.length; fi++) {
      var fid = frameIds[fi];
      var localItems = perFrame[fid];
      var owningRange = null;
      for (var ri = 0; ri < ranges.length; ri++) {
        if (String(ranges[ri].frameId) === String(fid)) { owningRange = ranges[ri]; break; }
      }
      var allowAutoSubmit = !!(command && command.allowSubmit === true &&
        frameIds.length === 1 &&
        !!owningRange &&
        owningRange.count === totalQuestions &&
        owningRange.count === localItems.length &&
        localItems.length === originalItems.length);
      var localCommand = {
        commandId: (command && command.commandId) || "",
        platformId: (command && command.platformId) || "",
        pageUrl: (command && command.pageUrl) || "",
        mode: command && command.mode,
        allowSubmit: allowAutoSubmit,
        items: localItems
      };
      try {
        var res = await chrome.scripting.executeScript({
          target: { tabId: tabId, frameIds: [parseInt(fid, 10)] },
          func: function (cmd) {
            return (typeof window.__satwBridge !== "undefined" && window.__satwBridge)
              ? window.__satwBridge.fill(cmd)
              : null;
          },
          args: [localCommand]
        });
        var frameReport = res && res[0] && res[0].result;
        if (!frameReport) {
          report.details.push("Khung " + fid + ": không nhận được báo cáo điền.");
          continue;
        }
        report.filledCount += frameReport.filledCount || 0;
        if (frameReport.submitted) report.submitted = true;
        if (frameReport.blockedReason) {
          report.blockedReason = report.blockedReason
            ? report.blockedReason + " | " + frameReport.blockedReason
            : frameReport.blockedReason;
        }
        if (frameReport.details && frameReport.details.length) {
          report.details = report.details.concat(frameReport.details);
        }
      } catch (e) {
        report.details.push("Lỗi khung " + fid + ": " + e.message);
      }
    }

    return report;
  }

  document.getElementById("btnPing").addEventListener("click", async function () {
    saveConfig();
    const url = baseUrlEl.value.trim().replace(/\/+$/, "") + "/health";
    try {
      const res = await fetch(url);
      const data = await res.json();
      setStatus("Kết nối SATW OK (v" + (data.version || "?") + ") · Lệnh chờ: " + (data.pendingCommands || 0));
    } catch (err) {
      setStatus("Không kết nối được SATW. Hãy mở SATW và bật Cầu nối Chrome ở tab M10.\n" + err.message);
    }
  });

  document.getElementById("btnSend").addEventListener("click", async function () {
    saveConfig();
    try {
      const tab = await getActiveTab();
      setStatus("Đang đọc câu hỏi trên trang...");
      const frameResults = await extractFrames(tab.id);
      const restriction = findAccessRestriction(frameResults);
      if (restriction) {
        setStatus("Đã chặn: " + restriction);
        return;
      }
      const payload = mergeFrameCaptures(frameResults);
      const url = baseUrlEl.value.trim().replace(/\/+$/, "") + "/capture";
      const r = await fetch(url, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "X-SATW-Token": tokenEl.value.trim()
        },
        body: JSON.stringify(payload)
      });
      const data = await r.json();
      if (!r.ok) {
        setStatus("SATW từ chối (" + r.status + "): " + (data.error || "Sai Token"));
        return;
      }
      if (!payload.questions || payload.questions.length === 0) {
        setStatus("Đã gửi sang SATW nhưng không tìm thấy câu hỏi trắc nghiệm nào trên trang (0 câu; chỉ gửi văn bản trang). Hãy đợi trang tải xong rồi thử lại; nếu bài tập nằm trong iframe hãy tải lại trang sau khi Reload Extension.");
        return;
      }
      setStatus("Đã gửi sang SATW: " + data.questionsReceived + " câu hỏi từ " + (payload.platformId || "trang hiện tại") + ".");
    } catch (err) {
      setStatus("Không đọc được DOM trang này: " + err.message);
    }
  });

  document.getElementById("btnFill").addEventListener("click", async function () {
    saveConfig();
    const base = baseUrlEl.value.trim().replace(/\/+$/, "");
    const token = tokenEl.value.trim();
    setStatus("Đang lấy lệnh điền từ SATW...");
    try {
      const tab = await getActiveTab();
      const r = await fetch(base + "/command/next", {
        headers: { "X-SATW-Token": token }
      });
      const data = await r.json();
      if (!r.ok) {
        setStatus("Lỗi xác thực SATW (" + r.status + "): " + (data.error || ""));
        return;
      }
      if (!data.hasCommand || !data.command) {
        setStatus("Chưa có lệnh điền nào đang chờ trong SATW. Hãy bấm 'Gửi lệnh điền sang Chrome' ở tab M10 trước.");
        return;
      }
      const report = await performFill(tab.id, data.command);
      try {
        await fetch(base + "/report", {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
            "X-SATW-Token": token
          },
          body: JSON.stringify(report)
        });
      } catch (_) { }
      let summary = "Đã điền " + report.filledCount + "/" + report.totalCount + " câu.";
      if (report.submitted) summary += "\nĐã tự nộp bài (Auto).";
      if (report.blockedReason) summary += "\nBị chặn: " + report.blockedReason;
      if (report.details && report.details.length) summary += "\n" + report.details.join("\n");
      setStatus(summary);
    } catch (err) {
      setStatus("Lỗi lấy lệnh từ SATW: " + err.message);
    }
  });
})();
