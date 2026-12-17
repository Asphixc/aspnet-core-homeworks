"""Exercise MVC forms, CSRF, Unicode search, paging and database photos."""
import base64
from http.cookiejar import CookieJar
import html
from html.parser import HTMLParser
import os
from pathlib import Path
import shutil
import socket
import subprocess
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode
from urllib.request import build_opener, HTTPCookieProcessor, Request

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / 'Homework08'
DOTNET = os.environ.get('DOTNET_EXECUTABLE') or shutil.which('dotnet')
subprocess.run([DOTNET, 'build', str(PROJECT), '--nologo'], check=True)
with socket.socket() as sock:
    sock.bind(('127.0.0.1', 0))
    PORT = sock.getsockname()[1]
BASE = f'http://127.0.0.1:{PORT}'
opener = build_opener(HTTPCookieProcessor(CookieJar()))
checks = 0


class Tokens(HTMLParser):
    token = None
    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == 'input' and attrs.get('name') == '__RequestVerificationToken':
            self.token = attrs['value']


def req(path, data=None, content_type=None, status=200):
    global checks
    if isinstance(data, dict):
        data = urlencode(data).encode()
        content_type = 'application/x-www-form-urlencoded'
    request = Request(BASE + path, data=data,
                      headers={} if content_type is None else {'Content-Type': content_type})
    try:
        response = opener.open(request, timeout=5)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        assert response.status == status, (path, response.status, raw[:400])
        checks += 1
        return raw, response.url, response.headers


def token(path):
    parser = Tokens()
    parser.feed(req(path)[0].decode())
    assert parser.token
    return parser.token


def fields(name):
    return {'Title': name, 'Author': 'Автор', 'PublishedYear': 2026, 'Description': 'Описание'}


def multipart(data, photo):
    boundary = 'mvc-test-boundary'
    parts = []
    for key, value in data.items():
        parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{value}\r\n'.encode())
    parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="Upload"; filename="cover.png"\r\nContent-Type: image/png\r\n\r\n'.encode() + photo + b'\r\n')
    parts.append(f'--{boundary}--\r\n'.encode())
    return b''.join(parts), f'multipart/form-data; boundary={boundary}'


def start(db, log):
    env = dict(os.environ, ConnectionStrings__Library=f'Data Source={db}')
    process = subprocess.Popen([DOTNET, str(PROJECT / 'bin/Debug/net11.0/Homework08.dll'), '--urls', BASE],
                               cwd=PROJECT, env=env, stdout=log, stderr=log)
    for _ in range(150):
        if process.poll() is not None:
            raise RuntimeError('MVC server exited')
        try:
            req('/')
            return process
        except (URLError, TimeoutError):
            time.sleep(.1)
    process.terminate()
    process.wait()
    raise RuntimeError('MVC server did not start')


with tempfile.TemporaryDirectory(prefix='mvc-smoke-') as tmp:
    with (Path(tmp) / 'server.log').open('w', encoding='utf-8') as log:
        process = start(Path(tmp) / 'library.db', log)
        try:
            req('/Books/Create', fields('No token'), status=400)
            for i in range(7):
                form = fields(f'Тестовая книга {i}') | {'__RequestVerificationToken': token('/Books/Create')}
                _, location, _ = req('/Books/Create', form)
                assert '/Books/Details/' in location
            data = html.unescape(req('/')[0].decode())
            assert data.count('<article>') == 6 and 'Страница 1 из 2' in data
            data = html.unescape(req('/?page=2')[0].decode())
            assert data.count('<article>') == 1
            search = '/?' + urlencode({'search': '  ТЕСТОВАЯ КНИГА 6  '})
            data = html.unescape(req(search)[0].decode())
            assert data.count('<article>') == 1 and 'Тестовая книга 6' in data
            req('/?page=0', status=404)
            req('/?page=3', status=404)
            assert 'Найдено: 0' in html.unescape(req('/?search=not-found')[0].decode())
            bad = fields('Invalid image') | {'__RequestVerificationToken': token('/Books/Create')}
            raw, content_type = multipart(bad, b'<script>invalid image</script>')
            assert 'PNG' in html.unescape(req('/Books/Create', raw, content_type)[0].decode())
            png = base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Y9Zl1sAAAAASUVORK5CYII=')
            form = fields('Photo book') | {'__RequestVerificationToken': token('/Books/Create')}
            raw, content_type = multipart(form, png)
            _, location, _ = req('/Books/Create', raw, content_type)
            book_id = int(location.rsplit('/', 1)[1])
            result, _, headers = req(f'/Books/Photo/{book_id}')
            assert result == png and headers['Content-Type'] == 'image/png'
            form = fields('Changed book') | {'__RequestVerificationToken': token(f'/Books/Edit/{book_id}')}
            raw, content_type = multipart(form, png + b'replaced')
            req(f'/Books/Edit/{book_id}', raw, content_type)
            assert req(f'/Books/Photo/{book_id}')[0] == png + b'replaced'
            req(f'/Books/Favorite/{book_id}', {'__RequestVerificationToken': token(f'/Books/Details/{book_id}')})
            assert 'Убрать из избранного' in html.unescape(req(f'/Books/Details/{book_id}')[0].decode())
            process.terminate()
            process.wait(timeout=10)
            process = start(Path(tmp) / 'library.db', log)
            assert req(f'/Books/Photo/{book_id}')[0] == png + b'replaced'
            form = fields('Changed book') | {'RemovePhoto': 'true', '__RequestVerificationToken': token(f'/Books/Edit/{book_id}')}
            req(f'/Books/Edit/{book_id}', form)
            req(f'/Books/Photo/{book_id}', status=404)
            req(f'/Books/Delete/{book_id}', {'__RequestVerificationToken': token(f'/Books/Delete/{book_id}')})
            req(f'/Books/Details/{book_id}', status=404)
        finally:
            process.terminate()
            process.wait(timeout=10)
print(f'PASS: {checks} MVC HTTP checks; forms, CSRF, search, paging, photo CRUD and persistence verified.')
