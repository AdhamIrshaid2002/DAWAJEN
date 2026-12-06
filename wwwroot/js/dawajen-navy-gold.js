/* DAWAJEN navy-gold enhancements — no business logic, no form submission hooks. */
(() => {
  'use strict';
  const boot = () => {
    const reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const cards = document.querySelectorAll('.dj-portal-card,.dj-home .dj-card');
    if (!reduce && 'IntersectionObserver' in window) {
      const observer = new IntersectionObserver(entries => {
        entries.forEach(entry => {
          if (!entry.isIntersecting) return;
          entry.target.classList.add('dj-theme-reveal');
          observer.unobserve(entry.target);
        });
      }, { threshold: .08 });
      cards.forEach(card => observer.observe(card));
    }
    // Mark only the active controller link (existing nav behavior is left intact).
    document.querySelectorAll('.dj-global-inner a.active').forEach(a => a.setAttribute('aria-current', 'page'));
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot, {once:true});
  else boot();
})();
