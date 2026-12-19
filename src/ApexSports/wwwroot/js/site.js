// Mobile navigation toggles (storefront + admin sidebar).
(function () {
  var navToggle = document.getElementById('navToggle');
  var mainNav = document.getElementById('mainNav');
  if (navToggle && mainNav) {
    navToggle.addEventListener('click', function () {
      var open = mainNav.classList.toggle('open');
      navToggle.setAttribute('aria-expanded', open ? 'true' : 'false');
    });
  }
  var adminToggle = document.getElementById('adminToggle');
  var adminSidebar = document.getElementById('adminSidebar');
  if (adminToggle && adminSidebar) {
    adminToggle.addEventListener('click', function () {
      adminSidebar.classList.toggle('open');
    });
    adminSidebar.addEventListener('click', function (e) {
      if (e.target.tagName === 'A') adminSidebar.classList.remove('open');
    });
  }
  // On small screens start with shop filters collapsed so products show first.
  if (window.innerWidth <= 900) {
    document.querySelectorAll('.filter-box').forEach(function (box) { box.removeAttribute('open'); });
  }
})();
