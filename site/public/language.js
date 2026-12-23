// Only the root chooses automatically. Shared links always keep their language.
(() => {
  const supported = ['fr', 'en', 'es'];
  let choice;
  try { choice = localStorage.getItem('jvb-language'); } catch {}
  const lang = supported.includes(choice) ? choice : (navigator.languages || [navigator.language])
    .map(tag => tag.split('-')[0].toLowerCase()).find(code => supported.includes(code)) || 'en';
  if (lang !== 'fr') location.replace('./' + lang + '/' + location.search + location.hash);
})();
