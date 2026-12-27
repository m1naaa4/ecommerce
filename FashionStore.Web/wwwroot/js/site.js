document.querySelector('.mobile-toggle')?.addEventListener('click', function () {
  const nav = document.querySelector('#main-nav');
  const open = nav.classList.toggle('open');
  this.setAttribute('aria-expanded', String(open));
});
const color = document.querySelector('#color');
const variant = document.querySelector('#variant');
if (color && variant) {
  const sync = () => {
    for (const opt of variant.options) {
      opt.hidden = opt.dataset.color !== color.value;
      opt.disabled = opt.hidden || Number(opt.dataset.stock) < 1;
    }
    const first = Array.from(variant.options).find(o => !o.disabled);
    if (first) variant.value = first.value;
    const button = document.querySelector('#variant-form button[type=submit]');
    if (button) button.disabled = !first;
  };
  color.addEventListener('change', sync);
  const updateStock = () => {
    const selected = variant.selectedOptions[0];
    const status = document.querySelector('#stock-status');
    if (status) status.textContent = selected && !selected.disabled ? `In stock · ${selected.dataset.stock} available` : 'Sold out';
    const price = document.querySelector('.detail-info .price');
    if (price && selected?.dataset.price) price.textContent = '€' + selected.dataset.price;
  };
  variant.addEventListener('change', updateStock);
  color.addEventListener('change', updateStock);
  sync();
  updateStock();
}
document.querySelectorAll('[data-qty]').forEach(button => button.addEventListener('click', () => {
  const input = document.querySelector('#quantity');
  if (input) input.value = Math.max(Number(input.min), Math.min(Number(input.max), Number(input.value) + Number(button.dataset.qty)));
}));
document.querySelectorAll('[data-copy-code]').forEach(button => button.addEventListener('click', async () => {
  const feedback = document.querySelector('.copy-feedback');
  try { await navigator.clipboard.writeText(button.dataset.copyCode); if (feedback) feedback.textContent = 'Code copied'; }
  catch { if (feedback) feedback.textContent = button.dataset.copyCode; }
}));
