'use strict';
const statusElement = document.querySelector('#status');
const forms = {categories: document.querySelector('#categories-form'), products: document.querySelector('#products-form')};
let categories = [];

async function api(path, method = 'GET', body) {
    const response = await fetch('/api/' + path, {method, headers: body === undefined ? {} : {'Content-Type': 'application/json'}, body: body === undefined ? undefined : JSON.stringify(body)});
    const text = await response.text();
    let data;
    try { data = text ? JSON.parse(text) : null; } catch { data = null; }
    if (!response.ok) throw new Error(data?.errors ? Object.values(data.errors).flat().join('\n') : data?.detail || data?.title || `Ошибка HTTP ${response.status}`);
    return data;
}

function render(kind, items, columns) {
    const target = document.querySelector('#' + kind);
    target.replaceChildren();
    for (const item of items) {
        const row = document.createElement('tr');
        for (const column of columns) {
            const cell = document.createElement('td');
            cell.textContent = column(item) ?? '';
            row.append(cell);
        }
        const actions = document.createElement('td');
        const edit = document.createElement('button');
        edit.textContent = 'Изменить';
        edit.onclick = () => {
            for (const key of ['id', 'name', 'description', 'price', 'categoryId']) {
                const field = forms[kind].elements.namedItem(key);
                if (field) field.value = item[key] ?? '';
            }
            forms[kind].elements.namedItem('name').focus();
        };
        const remove = document.createElement('button');
        remove.textContent = 'Удалить';
        remove.onclick = () => run(async () => {
            if (!confirm(`Удалить «${item.name}»?`)) return;
            await api(`${kind}/${item.id}`, 'DELETE');
            forms[kind].reset();
            await refresh();
            statusElement.textContent = 'Запись удалена';
        });
        actions.append(edit, remove);
        row.append(actions);
        target.append(row);
    }
}

async function refresh() {
    const [newCategories, products] = await Promise.all([api('categories'), api('products')]);
    categories = newCategories;
    const select = forms.products.elements.namedItem('categoryId');
    const selected = select.value;
    select.replaceChildren();
    for (const category of categories) {
        const option = document.createElement('option');
        option.value = category.id;
        option.textContent = category.name;
        select.append(option);
    }
    if (categories.some(x => String(x.id) === selected)) select.value = selected;
    render('categories', categories, [x => x.name, x => x.description]);
    render('products', products, [x => x.name, x => x.description, x => new Intl.NumberFormat('ru-RU', {minimumFractionDigits: 2}).format(x.price), x => categories.find(c => c.id === x.categoryId)?.name ?? x.categoryId]);
}

async function run(action) {
    statusElement.textContent = '';
    try { await action(); } catch (error) { statusElement.textContent = error.message; }
}

for (const [kind, form] of Object.entries(forms)) {
    form.addEventListener('reset', () => { form.elements.namedItem('id').value = ''; });
    form.onsubmit = event => {
        event.preventDefault();
        run(async () => {
            const values = new FormData(form);
            const id = values.get('id');
            const body = {name: values.get('name').trim(), description: values.get('description').trim()};
            if (kind === 'products') {
                body.price = Number(values.get('price'));
                body.categoryId = Number(values.get('categoryId'));
            }
            await api(kind + (id ? '/' + id : ''), id ? 'PUT' : 'POST', body);
            form.reset();
            await refresh();
            statusElement.textContent = 'Запись сохранена';
        });
    };
}
document.querySelector('#refresh').onclick = () => run(refresh);
run(refresh);
