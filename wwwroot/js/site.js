/* Shared behaviour: sidebar, confirm dialogs, file previews, token helper. */
(function () {
  'use strict';

  window.pcToken = function () {
    var el = document.querySelector('#af-form input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
  };

  // Mobile sidebar
  var sidebar = document.getElementById('sidebar');
  var backdrop = document.getElementById('sidebarBackdrop');
  var toggle = document.getElementById('sidebarToggle');
  function setSidebar(open) {
    if (!sidebar) return;
    sidebar.classList.toggle('open', open);
    if (backdrop) backdrop.classList.toggle('show', open);
    if (toggle) toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
  }
  if (toggle) toggle.addEventListener('click', function () { setSidebar(!sidebar.classList.contains('open')); });
  if (backdrop) backdrop.addEventListener('click', function () { setSidebar(false); });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape') setSidebar(false); });

  // Confirmation dialog for forms/buttons with data-confirm
  var modalEl = document.getElementById('confirmModal');
  if (modalEl && window.bootstrap) {
    var modal = new bootstrap.Modal(modalEl);
    var pendingForm = null;
    var msg = document.getElementById('confirmMessage');
    var okBtn = document.getElementById('confirmOk');
    document.addEventListener('submit', function (e) {
      var form = e.target;
      var text = form.getAttribute('data-confirm');
      if (!text || form.dataset.confirmed === '1') return;
      e.preventDefault();
      pendingForm = form;
      msg.textContent = text;
      okBtn.textContent = form.getAttribute('data-confirm-button') || 'Confirm';
      modal.show();
    }, true);
    okBtn.addEventListener('click', function () {
      if (!pendingForm) return;
      pendingForm.dataset.confirmed = '1';
      modal.hide();
      pendingForm.submit();
    });
  }

  // Image preview for <input type=file data-preview="#imgId">
  document.querySelectorAll('input[type=file][data-preview]').forEach(function (input) {
    input.addEventListener('change', function () {
      var img = document.querySelector(input.getAttribute('data-preview'));
      if (!img || !input.files || !input.files[0]) return;
      var reader = new FileReader();
      reader.onload = function (ev) { img.src = ev.target.result; img.classList.remove('d-none'); };
      reader.readAsDataURL(input.files[0]);
    });
  });

  // Disable submit buttons after a valid submit to prevent double posts.
  document.addEventListener('submit', function (e) {
    var form = e.target;
    if (form.dataset.confirm && form.dataset.confirmed !== '1') return;
    if (window.jQuery && jQuery.validator && !jQuery(form).valid()) return;
    form.querySelectorAll('button[type=submit][data-busy]').forEach(function (b) {
      setTimeout(function () { b.disabled = true; b.dataset.label = b.innerHTML; b.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Saving'; }, 0);
    });
  });

  // Auto-dismiss success alerts
  document.querySelectorAll('.alert-success[data-autohide]').forEach(function (a) {
    setTimeout(function () { a.remove(); }, 6000);
  });
})();
