"""End-to-end API checks against an isolated SQLite database."""
import json
import os
from pathlib import Path
import shutil
import socket
import subprocess
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / 'Homework09' / 'ProductCatalog.Api.csproj'
DOTNET = os.environ.get('DOTNET_EXECUTABLE') or shutil.which('dotnet')
if not DOTNET:
    raise SystemExit('Install .NET SDK 11 or set DOTNET_EXECUTABLE.')
subprocess.run([DOTNET, 'build', str(PROJECT), '--nologo'], check=True)
DLL = PROJECT.parent / 'bin' / 'Debug' / 'net11.0' / 'ProductCatalog.Api.dll'
with socket.socket() as sock:
    sock.bind(('127.0.0.1', 0))
    port = sock.getsockname()[1]
BASE = f'http://127.0.0.1:{port}'
checks = 0


def request(method, path, status, body=None):
    global checks
    payload = None if body is None else json.dumps(body).encode()
    req = Request(BASE + path, data=payload, method=method,
                  headers={'Content-Type': 'application/json'})
    try:
        response = urlopen(req, timeout=5)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        actual = response.status
        data = (json.loads(raw) if 'json' in response.headers.get('Content-Type', '') else raw.decode()) if raw else None
        assert actual == status, (method, path, status, actual, data)
        checks += 1
        return data, response.headers


def start(db_path, log):
    env = dict(os.environ, ASPNETCORE_ENVIRONMENT='Production',
               ConnectionStrings__Catalog=f'Data Source={db_path};Foreign Keys=True')
    process = subprocess.Popen([DOTNET, str(DLL), '--urls', BASE], env=env,
                               cwd=PROJECT.parent, stdout=log, stderr=log)
    for _ in range(150):
        if process.poll() is not None:
            raise RuntimeError('API exited; inspect server.log')
        try:
            assert 'client.js' in request('GET', '/', 200)[0]
            assert 'fetch(' in request('GET', '/client.js', 200)[0]
            with urlopen(BASE, timeout=.5):
                return process
        except (URLError, TimeoutError):
            time.sleep(.1)
    process.terminate()
    process.wait(timeout=10)
    raise RuntimeError('API did not start')


def stop(process):
    process.terminate()
    try:
        process.wait(timeout=10)
    except subprocess.TimeoutExpired:
        process.kill()
        process.wait()


with tempfile.TemporaryDirectory(prefix='catalog-smoke-') as temp:
    db_path = Path(temp) / 'test.db'
    with (Path(temp) / 'server.log').open('w', encoding='utf-8') as log:
        process = start(db_path, log)
        try:
            assert request('GET', '/api/categories', 200)[0] == []
            assert request('GET', '/api/products', 200)[0] == []
            request('POST', '/api/categories', 400, {})
            request('POST', '/api/categories', 400, {'name': '   '})
            request('POST', '/api/categories', 400, {'name': 'x' * 201})
            category, headers = request('POST', '/api/categories', 201, {'name': ' Books '})
            cid = category['id']
            assert category['name'] == 'Books' and category['description'] is None
            assert headers['Location'].endswith(f'/api/categories/{cid}')
            request('GET', f'/api/categories/{cid}', 200)
            request('PUT', f'/api/categories/{cid}', 204, {'name': 'Literature', 'description': 'Updated'})
            assert request('GET', '/api/categories', 200)[0][0]['name'] == 'Literature'
            product = {'name': 'Novel', 'description': 'Paper edition', 'price': 19.95, 'categoryId': cid}
            for field in product:
                invalid = {k: v for k, v in product.items() if k != field}
                request('POST', '/api/products', 400, invalid)
            for patch in [{'price': -1}, {'categoryId': 0}, {'categoryId': 999999}, {'name': ' '}, {'description': ''}]:
                request('POST', '/api/products', 400, product | patch)
            created, headers = request('POST', '/api/products', 201, product)
            pid = created['id']
            assert created['price'] == 19.95
            assert headers['Location'].endswith(f'/api/products/{pid}')
            assert request('GET', '/api/products', 200)[0][0]['id'] == pid
            request('DELETE', f'/api/categories/{cid}', 409)
            request('PUT', f'/api/products/{pid}', 400, product | {'categoryId': 999999})
            request('PUT', f'/api/products/{pid}', 204, product | {'price': 0, 'name': 'Free book'})
            assert request('GET', f'/api/products/{pid}', 200)[0]['price'] == 0
            for entity in ['products', 'categories']:
                request('GET', f'/api/{entity}/999999', 404)
                request('DELETE', f'/api/{entity}/999999', 404)
                body = product if entity == 'products' else {'name': 'None'}
                request('PUT', f'/api/{entity}/999999', 404, body)
            stop(process)
            process = start(db_path, log)
            assert request('GET', f'/api/products/{pid}', 200)[0]['name'] == 'Free book'
            assert request('GET', f'/api/categories/{cid}', 200)[0]['name'] == 'Literature'
            request('DELETE', f'/api/products/{pid}', 204)
            request('DELETE', f'/api/categories/{cid}', 204)
            assert request('GET', '/api/products', 200)[0] == []
            assert request('GET', '/api/categories', 200)[0] == []
        finally:
            stop(process)
print(f'PASS: {checks} HTTP checks; CRUD, validation, references and persistence verified.')
