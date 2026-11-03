/* Consultation chat over SignalR. The server re-checks that the caller belongs to the appointment. */
(function () {
  'use strict';
  var root = document.getElementById('chatRoot');
  if (!root || !window.signalR) return;
  var appointmentId = parseInt(root.dataset.appointment, 10);
  var me = root.dataset.me;
  var stream = document.getElementById('chatStream');
  var form = document.getElementById('chatForm');
  var input = document.getElementById('chatInput');
  var status = document.getElementById('chatStatus');

  function scroll() { stream.scrollTop = stream.scrollHeight; }
  function add(m) {
    var mine = m.senderId === me;
    var d = document.createElement('div'); d.className = 'msg' + (mine ? ' mine' : '');
    var meta = document.createElement('div'); meta.className = 'm-meta'; meta.textContent = (mine ? 'You' : m.sender) + ' · ' + m.sentAt;
    var t = document.createElement('div'); t.className = 'm-text'; t.textContent = m.content;
    d.appendChild(meta); d.appendChild(t); stream.appendChild(d);
    var empty = document.getElementById('chatEmpty'); if (empty) empty.remove();
    scroll();
  }

  var conn = new signalR.HubConnectionBuilder().withUrl('/hubs/chat').withAutomaticReconnect().build();
  conn.on('ReceiveMessage', function (m) { add(m); if (m.senderId !== me) conn.invoke('MarkRead', appointmentId).catch(function () {}); });
  conn.onreconnecting(function () { status.textContent = 'Reconnecting…'; });
  conn.onreconnected(function () { status.textContent = 'Connected'; conn.invoke('Join', appointmentId); });

  conn.start().then(function () { status.textContent = 'Connected'; return conn.invoke('Join', appointmentId); })
    .catch(function (e) { status.textContent = 'Could not connect: ' + (e && e.message ? e.message : e); });

  form.addEventListener('submit', function (e) {
    e.preventDefault();
    var text = input.value.trim();
    if (!text) return;
    input.disabled = true;
    conn.invoke('Send', appointmentId, text).then(function () { input.value = ''; })
      .catch(function (err) { status.textContent = (err && err.message ? err.message.replace(/^.*HubException: /, '') : 'Message not sent'); })
      .finally(function () { input.disabled = false; input.focus(); });
  });
  input.addEventListener('keydown', function (e) { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); form.requestSubmit(); } });
  scroll();
})();
