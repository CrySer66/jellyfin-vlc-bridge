'use strict';

const $ = selector => document.querySelector(selector);
const $$ = selector => [...document.querySelectorAll(selector)];
const language = $('.language');
const toggle = $('.toggle');
const nav = $('#nav');

function menu(open) {
  toggle.setAttribute('aria-expanded', String(open));
  nav.classList.toggle('open', open);
}
toggle.addEventListener('click', () => menu(!nav.classList.contains('open')));
document.addEventListener('click', event => {
  if (!event.target.closest('.toggle')) menu(false);
  if (!event.target.closest('.language')) language.open = false;
});
document.addEventListener('keydown', event => {
  if (event.key !== 'Escape') return;
  if (language.open) {
    language.open = false;
    language.querySelector('summary').focus();
  }
  if (nav.classList.contains('open')) {
    menu(false);
    toggle.focus();
  }
});
function selectTopic() {
  const support = location.hash === '#help';
  $('#questions').hidden = support;
  $('#solutions').hidden = !support;
  $('#help').setAttribute('aria-current', String(support));
  $('#faq').setAttribute('aria-current', String(!support));
  for (const link of $$('.language a')) {
    link.hash = location.hash;
  }
}
selectTopic();
window.addEventListener('hashchange', selectTopic);
for (const link of $$('.language a')) {
  link.addEventListener('click', () => {
    try { localStorage.setItem('jvb-language', link.lang); } catch {}
  });
}

const demo = $('#demo');
const form = demo.querySelector('form');
const frames = [...demo.querySelectorAll('.frame')];
function step(index) {
  frames.forEach((frame, i) => { frame.hidden = index !== i; });
  $('.demo-foot b span').textContent = (index + 1) + '/' + frames.length;
  if (index === 2) {
    const data = new FormData(form);
    $('.summary').textContent = 'Horizon  ·  ' + data.get('quality') + '  ·  ' + data.get('resume') + ' / 1:48:00';
  }
  if (demo.open) frames[index].querySelector('button, input:checked, a').focus({preventScroll: true});
}
for (const button of $$('[data-go]')) {
  button.addEventListener('click', () => step(Number(button.dataset.go)));
}
form.addEventListener('submit', event => {
  event.preventDefault();
  step(2);
});
demo.querySelector('a').addEventListener('click', () => demo.close());
for (const dialog of $$('dialog')) {
  dialog.querySelector('.dismiss').addEventListener('click', () => dialog.close());
  dialog.addEventListener('click', event => {
    const box = dialog.getBoundingClientRect();
    if (event.clientX < box.left || event.clientX > box.right || event.clientY < box.top || event.clientY > box.bottom) dialog.close();
  });
}
if ('showModal' in demo) {
  for (const button of $$('[data-show]')) {
    button.hidden = false;
    button.addEventListener('click', event => {
      event.preventDefault();
      const dialog = document.getElementById(button.dataset.show);
      if (dialog === demo) {
        form.reset();
        step(0);
      } else {
        const image = dialog.querySelector('img');
        image.src = image.dataset.src;
      }
      dialog.showModal();
    });
  }
}
document.documentElement.classList.add('interactive');
