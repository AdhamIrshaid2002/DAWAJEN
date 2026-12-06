/* DAWAJEN UI enhancements. No financial form mutation. */
(() => {
  'use strict';
  const ready = () => {
    const navToggle = document.getElementById('djNavToggle');
    const mobileNav = document.getElementById('djMobileNav');
    if (navToggle && mobileNav) {
      navToggle.addEventListener('click', () => {
        const open = mobileNav.classList.toggle('dj-open');
        navToggle.setAttribute('aria-expanded', String(open));
      });
      document.addEventListener('keydown', e => {
        if (e.key === 'Escape' && mobileNav.classList.contains('dj-open')) {
          mobileNav.classList.remove('dj-open');
          navToggle.setAttribute('aria-expanded', 'false'); navToggle.focus();
        }
      });
    }
    const search = document.getElementById('djPortalSearch');
    if (search) {
      const cards = [...document.querySelectorAll('.dj-portal-card')];
      const sections = [...document.querySelectorAll('.dj-portal-section')];
      const empty = document.getElementById('djSearchEmpty');
      const norm = s => (s || '').toLocaleLowerCase('ar').normalize('NFKD').replace(/[\u064b-\u065f]/g,'').trim();
      const apply = () => {
        const q = norm(search.value); let found = 0;
        cards.forEach(c => {
          const match = !q || norm(c.textContent + ' ' + (c.dataset.search || '')).includes(q);
          c.hidden = !match; if (match) found++;
        });
        sections.forEach(s => s.hidden = ![...s.querySelectorAll('.dj-portal-card')].some(c => !c.hidden));
        if (empty) empty.hidden = found !== 0;
      };
      search.addEventListener('input', apply);
      document.addEventListener('keydown', e => {
        const t = e.target;
        if (e.key === '/' && !e.ctrlKey && !e.metaKey && !(t instanceof HTMLInputElement) && !(t instanceof HTMLTextAreaElement) && !(t instanceof HTMLSelectElement)) {
          e.preventDefault(); search.focus();
        }
        if (e.key === 'Escape' && document.activeElement === search) { search.value='';apply();search.blur(); }
      });
    }
    // In-page table searching is opt-in via data-dj-search-table.
    document.querySelectorAll('[data-dj-search-table]').forEach(box => {
      const inp=box.querySelector('input[type="search"]');const table=box.querySelector('table');
      if (!inp || !table) return;
      inp.addEventListener('input', () => {
        const q=inp.value.trim().toLocaleLowerCase();
        table.querySelectorAll('tbody tr').forEach(r => {r.hidden = !r.textContent.toLocaleLowerCase().includes(q);});
      });
    });
    // Animate portal cards only if motion preference permits.
    if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    if ('IntersectionObserver' in window) {
      const o = new IntersectionObserver(entries => entries.forEach(e => {if(e.isIntersecting){e.target.classList.add('dj-reveal');o.unobserve(e.target);}}),{threshold:.06});
      document.querySelectorAll('.dj-portal-card').forEach(c => o.observe(c));
    }
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', ready);
  else ready();
})();
