/* Notification bell: loads the summary, listens to SignalR, marks items read. */
(function () {
  'use strict';
  var badge = document.getElementById('notifBadge');
  var list = document.getElementById('notifList');
  if (!badge || !list) return;

  var icons = { Reminder: 'bi-alarm', MedicalRecord: 'bi-journal-medical', Appointment: 'bi-calendar-check', VetApproval: 'bi-patch-check',
                Announcement: 'bi-megaphone', Support: 'bi-life-preserver', Complaint: 'bi-flag', Message: 'bi-chat-dots', System: 'bi-stars' };

  function setCount(n) {
    badge.textContent = n > 99 ? '99+' : n;
    badge.classList.toggle('d-none', n <= 0);
    document.title = (n > 0 ? '(' + n + ') ' : '') + document.title.replace(/^\(\d+\)\s*/, '');
  }

  function el(tag, cls, text) { var e = document.createElement(tag); if (cls) e.className = cls; if (text) e.textContent = text; return e; }

  function render(item, prepend) {
    var btn = el('button', 'notif-item' + (item.isRead === false || item.isRead === undefined ? ' unread' : ''));
    btn.type = 'button';
    btn.dataset.id = item.id; btn.dataset.link = item.link || '';
    var icon = el('span', 'n-icon'); var i = el('i', 'bi ' + (icons[item.type] || 'bi-bell')); icon.appendChild(i);
    var body = el('span');
    body.appendChild(el('div', 'n-title', item.title));
    body.appendChild(el('div', 'n-msg', item.message));
    body.appendChild(el('div', 'n-time', item.createdAt));
    btn.appendChild(icon); btn.appendChild(body);
    btn.addEventListener('click', function () { openItem(btn); });
    var empty = list.querySelector('.notif-empty');
    if (empty) empty.remove();
    if (prepend) list.insertBefore(btn, list.firstChild); else list.appendChild(btn);
  }

  function post(url) {
    return fetch(url, { method: 'POST', headers: { 'RequestVerificationToken': window.pcToken(), 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' });
  }

  function openItem(btn) {
    post('/Notifications/Read/' + btn.dataset.id).then(function (r) { return r.ok ? r.json() : null; }).then(function (data) {
      if (btn.classList.contains('unread')) { btn.classList.remove('unread'); setCount(Math.max(0, (parseInt(badge.textContent, 10) || 1) - 1)); }
      var link = (data && data.link) || btn.dataset.link;
      if (link) window.location.href = link;
    });
  }

  function load() {
    fetch('/Notifications/Summary', { credentials: 'same-origin' }).then(function (r) { return r.ok ? r.json() : null; }).then(function (d) {
      if (!d) return;
      list.innerHTML = '';
      setCount(d.unread);
      if (!d.items.length) list.appendChild(el('div', 'notif-empty', 'You are all caught up.'));
      d.items.forEach(function (n) { render(n, false); });
    });
  }

  var markAll = document.getElementById('markAllBtn');
  if (markAll) markAll.addEventListener('click', function () {
    post('/Notifications/MarkAllRead').then(function () { list.querySelectorAll('.unread').forEach(function (n) { n.classList.remove('unread'); }); setCount(0); });
  });

  function toast(n) {
    var stack = document.getElementById('toastStack');
    if (!stack) return;
    var a = el('a', 'toast-pc'); a.href = n.link || '/Notifications';
    var i = el('i', 'bi ' + (icons[n.type] || 'bi-bell')); i.style.fontSize = '1.3rem';
    var b = el('div'); b.appendChild(el('div', 't-title', n.title)); b.appendChild(el('div', 't-msg', n.message));
    a.appendChild(i); a.appendChild(b); stack.appendChild(a);
    setTimeout(function () { a.remove(); }, 6000);
  }

  load();

  if (window.signalR) {
    var conn = new signalR.HubConnectionBuilder().withUrl('/hubs/notifications').withAutomaticReconnect().build();
    conn.on('ReceiveNotification', function (n) {
      n.isRead = false;
      render(n, true);
      setCount((parseInt(badge.textContent, 10) || 0) + 1);
      toast(n);
    });
    conn.onreconnected(load); // catch up with anything missed while offline
    conn.start().catch(function () { /* the bell still works through page loads */ });
  }
})();
