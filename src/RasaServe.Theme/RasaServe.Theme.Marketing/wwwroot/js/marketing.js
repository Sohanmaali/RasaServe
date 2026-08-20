/* ==========================================================================
   Marketing site behaviour.
   No dependencies. Every widget degrades to readable static content if this
   file fails to load, so nothing here is required to see the page.
   ========================================================================== */

(function () {
  'use strict';

  var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  function all(selector, root) {
    return Array.prototype.slice.call((root || document).querySelectorAll(selector));
  }

  /* ------------------------------------------------------ sticky header --- */

  function stickyHeader() {
    var header = document.querySelector('[data-rs-header]');
    if (!header) { return; }

    var ticking = false;

    function apply() {
      header.classList.toggle('is-stuck', window.scrollY > 8);
      ticking = false;
    }

    window.addEventListener('scroll', function () {
      if (!ticking) {
        ticking = true;
        window.requestAnimationFrame(apply);
      }
    }, { passive: true });

    apply();
  }

  /* -------------------------------------------------------- mobile menu --- */

  function mobileMenu() {
    var burger = document.querySelector('[data-rs-burger]');
    var drawer = document.querySelector('[data-rs-drawer]');
    if (!burger || !drawer) { return; }

    function setOpen(open) {
      burger.setAttribute('aria-expanded', String(open));
      drawer.classList.toggle('is-open', open);
    }

    burger.addEventListener('click', function () {
      setOpen(burger.getAttribute('aria-expanded') !== 'true');
    });

    drawer.addEventListener('click', function (event) {
      if (event.target.closest('a')) { setOpen(false); }
    });

    document.addEventListener('keydown', function (event) {
      if (event.key === 'Escape') { setOpen(false); }
    });
  }

  /* ---------------------------------------------------------- scrollspy --- */

  function scrollSpy() {
    var links = all('[data-rs-nav] a[href^="#"]');
    if (!links.length || !('IntersectionObserver' in window)) { return; }

    var byId = {};
    var sections = [];

    links.forEach(function (link) {
      var section = document.getElementById(link.getAttribute('href').slice(1));
      if (section) {
        byId[section.id] = link;
        sections.push(section);
      }
    });

    var observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (!entry.isIntersecting) { return; }
        links.forEach(function (link) { link.classList.remove('is-active'); });
        byId[entry.target.id].classList.add('is-active');
      });
    }, { rootMargin: '-45% 0px -50% 0px' });

    sections.forEach(function (section) { observer.observe(section); });
  }

  /* ---------------------------------------------------- catalogue filter --- */

  /* Hides themes outside the chosen trade. Without JS every theme is visible,
     which is the correct fallback for a catalogue. */
  function catalogueFilter() {
    var root = document.querySelector('[data-rs-catalogue]');
    if (!root) { return; }

    var buttons = all('button[data-filter]', root);
    var themes = all('[data-theme-group]', root);
    var count = root.querySelector('[data-filter-count]');
    if (!buttons.length || !themes.length) { return; }

    function show(group) {
      var shown = 0;

      buttons.forEach(function (button) {
        button.setAttribute('aria-pressed', String(button.dataset.filter === group));
      });

      themes.forEach(function (theme) {
        var match = group === 'all' || theme.dataset.themeGroup === group;
        theme.hidden = !match;
        if (match) { shown++; }
      });

      if (count) {
        count.textContent = shown + (shown === 1 ? ' theme' : ' themes');
      }
    }

    root.addEventListener('click', function (event) {
      var button = event.target.closest('button[data-filter]');
      if (button) { show(button.dataset.filter); }
    });

    show('all');
  }

  /* ------------------------------------------------------ billing toggle --- */

  function billingToggle() {
    var root = document.querySelector('[data-rs-pricing]');
    if (!root) { return; }

    var buttons = all('button[data-cycle]', root);
    var plans = all('[data-monthly]', root);

    function show(cycle) {
      buttons.forEach(function (button) {
        button.setAttribute('aria-pressed', String(button.dataset.cycle === cycle));
      });

      plans.forEach(function (plan) {
        var amount = plan.querySelector('[data-plan-amount]');
        var billed = plan.querySelector('[data-plan-billed]');
        var monthly = Number(plan.dataset.monthly);

        if (cycle === 'annual') {
          // Two months free - the discount the copy promises.
          var perMonth = Math.round(monthly * 10 / 12);
          amount.textContent = perMonth.toLocaleString('en-IN');
          billed.textContent = 'Billed annually at ₹' + (monthly * 10).toLocaleString('en-IN');
        } else {
          amount.textContent = monthly.toLocaleString('en-IN');
          billed.textContent = 'Billed monthly, cancel anytime';
        }
      });
    }

    root.addEventListener('click', function (event) {
      var button = event.target.closest('button[data-cycle]');
      if (button) { show(button.dataset.cycle); }
    });

    show('monthly');
  }

  /* ------------------------------------------------------------------ faq --- */

  function faq() {
    var root = document.querySelector('[data-rs-faq]');
    if (!root) { return; }

    root.addEventListener('click', function (event) {
      var button = event.target.closest('.rs-q__btn');
      if (!button) { return; }

      var item = button.closest('.rs-q');
      var open = button.getAttribute('aria-expanded') === 'true';

      // One answer at a time keeps the section scannable.
      all('.rs-q', root).forEach(function (other) {
        other.classList.remove('is-open');
        other.querySelector('.rs-q__btn').setAttribute('aria-expanded', 'false');
      });

      if (!open) {
        item.classList.add('is-open');
        button.setAttribute('aria-expanded', 'true');
      }
    });
  }

  /* --------------------------------------------------------------- reveal --- */

  function reveal() {
    var targets = all('.rs-reveal');
    if (!targets.length) { return; }

    if (reduceMotion || !('IntersectionObserver' in window)) {
      targets.forEach(function (target) { target.classList.add('is-in'); });
      return;
    }

    var observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (!entry.isIntersecting) { return; }
        entry.target.style.transitionDelay = (entry.target.dataset.revealDelay || '0') + 'ms';
        entry.target.classList.add('is-in');
        observer.unobserve(entry.target);
      });
    }, { rootMargin: '0px 0px -8% 0px', threshold: 0.08 });

    targets.forEach(function (target) { observer.observe(target); });
  }

  /* ------------------------------------------------------------- counters --- */

  function counters() {
    var targets = all('[data-count-to]');
    if (!targets.length) { return; }

    function run(el) {
      var to = Number(el.dataset.countTo);

      if (reduceMotion) {
        el.textContent = to.toLocaleString('en-IN');
        return;
      }

      var started = null;
      var duration = 900;

      function frame(now) {
        if (started === null) { started = now; }
        var progress = Math.min((now - started) / duration, 1);
        var eased = 1 - Math.pow(1 - progress, 3);
        el.textContent = Math.round(to * eased).toLocaleString('en-IN');
        if (progress < 1) { window.requestAnimationFrame(frame); }
      }

      window.requestAnimationFrame(frame);
    }

    if (!('IntersectionObserver' in window)) {
      targets.forEach(run);
      return;
    }

    var observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (!entry.isIntersecting) { return; }
        run(entry.target);
        observer.unobserve(entry.target);
      });
    }, { threshold: 0.5 });

    targets.forEach(function (target) { observer.observe(target); });
  }

  /* ----------------------------------------------------------------- boot --- */

  function boot() {
    stickyHeader();
    mobileMenu();
    scrollSpy();
    catalogueFilter();
    billingToggle();
    faq();
    reveal();
    counters();
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
  } else {
    boot();
  }
})();
