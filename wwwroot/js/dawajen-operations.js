(() => {
  const root = document.querySelector('.dj-ops');
  if (!root) return;
  const input = document.getElementById('djNoticeSearch');
  const buttons = [...root.querySelectorAll('.dj-ops-filters button')];
  const notices = [...root.querySelectorAll('#djNotices .dj-ops-notice')];
  const empty = document.getElementById('djNoNotices');
  let category = 'all';
  function update() {
    const q = (input?.value ?? '').trim().toLocaleLowerCase('ar');
    let visible = 0;
    notices.forEach(n => {
      const matches = (category === 'all' || n.dataset.category === category) && n.textContent.toLocaleLowerCase('ar').includes(q);
      n.hidden = !matches;
      if (matches) visible++;
    });
    if (empty) empty.classList.toggle('d-none', visible !== 0);
  }
  buttons.forEach(b => b.addEventListener('click', () => {
    category = b.dataset.filter;
    buttons.forEach(x => x.classList.toggle('active', x === b));
    update();
  }));
  input?.addEventListener('input', update);
})();
