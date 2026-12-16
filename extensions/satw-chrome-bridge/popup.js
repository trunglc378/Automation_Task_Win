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

  function getActiveTab(cb) {
    chrome.tabs.query({ active: true, currentWindow: true }, function (tabs) {
      if (!tabs || !tabs.length) {
        setStatus("Không tìm thấy tab đang mở.");
        return;
      }
      cb(tabs[0]);
    });
  }

  function sendTabMessage(tabId, message, cb) {
    chrome.tabs.sendMessage(tabId, message, function (resp) {
      if (chrome.runtime.lastError) {
        chrome.scripting.executeScript({ target: { tabId: tabId }, files: ["content.js"] }, function () {
          chrome.tabs.sendMessage(tabId, message, function (resp2) {
            cb(resp2, chrome.runtime.lastError);
          });
        });
        return;
      }
      cb(resp, null);
    });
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

  document.getElementById("btnSend").addEventListener("click", function () {
    saveConfig();
    getActiveTab(function (tab) {
      setStatus("Đang đọc câu hỏi trên trang...");
      sendTabMessage(tab.id, { type: "SATW_EXTRACT" }, async function (resp, err) {
        if (err || !resp || !resp.ok) {
          setStatus("Không đọc được DOM trang này (tránh trang chrome:// hoặc trang bị hạn chế).");
          return;
        }
        const url = baseUrlEl.value.trim().replace(/\/+$/, "") + "/capture";
        try {
          const r = await fetch(url, {
            method: "POST",
            headers: {
              "Content-Type": "application/json",
              "X-SATW-Token": tokenEl.value.trim()
            },
            body: JSON.stringify(resp.payload)
          });
          const data = await r.json();
          if (!r.ok) {
            setStatus("SATW từ chối (" + r.status + "): " + (data.error || "Sai Token"));
            return;
          }
          setStatus("Đã gửi sang SATW: " + data.questionsReceived + " câu hỏi từ " + (resp.payload.platformId || "trang hiện tại") + ".");
        } catch (e) {
          setStatus("Lỗi gửi sang SATW: " + e.message);
        }
      });
    });
  });

  document.getElementById("btnFill").addEventListener("click", async function () {
    saveConfig();
    const base = baseUrlEl.value.trim().replace(/\/+$/, "");
    const token = tokenEl.value.trim();
    setStatus("Đang lấy lệnh điền từ SATW...");
    try {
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
      getActiveTab(function (tab) {
        sendTabMessage(tab.id, { type: "SATW_FILL", command: data.command }, async function (resp, err) {
          if (err || !resp || !resp.ok) {
            setStatus("Không điền được vào trang hiện tại.");
            return;
          }
          const report = resp.report;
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
        });
      });
    } catch (e) {
      setStatus("Lỗi lấy lệnh từ SATW: " + e.message);
    }
  });
})();
