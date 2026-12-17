"""Verify Clients API against a uniquely named, disposable SQL LocalDB database."""
import json
import os
from pathlib import Path
import re
import shutil
import socket
import subprocess
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen
import uuid

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / 'Homework10'
DOTNET = os.environ.get('DOTNET_EXECUTABLE') or shutil.which('dotnet')
SQLCMD = shutil.which('sqlcmd')
if not SQLCMD:
    raise SystemExit('Install SQL Server sqlcmd / ODBC tools to run and clean up this LocalDB test.')
subprocess.run([DOTNET, 'build', str(PROJECT), '--nologo'], check=True)
DATABASE = 'AspnetHomework_Test_' + uuid.uuid4().hex
SERVER = r'(localdb)\MSSQLLocalDB'
with socket.socket() as sock:
    sock.bind(('127.0.0.1', 0))
    PORT = sock.getsockname()[1]
BASE = f'http://127.0.0.1:{PORT}'
checks = 0


def req(method, path, status, body=None):
    global checks
    request = Request(BASE + path, method=method, data=None if body is None else json.dumps(body).encode(),
                      headers={'Content-Type': 'application/json'})
    try:
        response = urlopen(request, timeout=10)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        data = json.loads(raw) if raw else None
        assert response.status == status, (method, path, response.status, data)
        checks += 1
        return data, response.headers


def start(log):
    env = dict(os.environ, ConnectionStrings__Clients=f'Server={SERVER};Database={DATABASE};Trusted_Connection=True;TrustServerCertificate=True')
    process = subprocess.Popen([DOTNET, str(PROJECT / 'bin/Debug/net11.0/Homework10.dll'), '--urls', BASE],
                               cwd=PROJECT, env=env, stdout=log, stderr=log)
    for _ in range(600):
        if process.poll() is not None:
            log.flush()
            raise RuntimeError('Clients API exited during startup')
        try:
            req('GET', '/api/clients', 200)
            return process
        except (URLError, TimeoutError):
            time.sleep(.1)
    process.terminate()
    process.wait()
    raise RuntimeError('Clients API did not start')


process = None
try:
    with tempfile.TemporaryDirectory(prefix='clients-smoke-', ignore_cleanup_errors=True) as tmp:
        with (Path(tmp) / 'server.log').open('w', encoding='utf-8') as log:
            process = start(log)
            schema = req('GET', '/swagger/v1/swagger.json', 200)[0]
            assert '/api/clients' in schema['paths'] and '/api/founders' in schema['paths']
            founder_body = {'inn': '123456789012', 'fullName': 'First Founder'}
            founder, headers = req('POST', '/api/founders', 201, founder_body)
            fid = founder['id']
            assert headers['Location'].endswith(f'/api/founders/{fid}')
            req('POST', '/api/founders', 409, founder_body)
            req('POST', '/api/founders', 400, founder_body | {'inn': '123'})
            req('POST', '/api/founders', 400, founder_body | {'fullName': '   '})
            body = {'inn': '1234567890', 'name': 'Company', 'type': 'LegalEntity', 'founderIds': [fid]}
            for patch in [{'inn': '123'}, {'type': 'Unknown'}, {'type': 1}, {'type': None}, {'name': ' '}, {'founderIds': [fid, fid]}, {'founderIds': [999999]}, {'founderIds': None}]:
                req('POST', '/api/clients', 400, body | patch)
            client, headers = req('POST', '/api/clients', 201, body)
            cid = client['id']
            assert headers['Location'].endswith(f'/api/clients/{cid}')
            assert client['founders'][0]['id'] == fid
            created_at = client['createdAt']
            req('POST', '/api/clients', 409, body)
            req('DELETE', f'/api/founders/{fid}', 409)
            ip = {'inn': '987654321012', 'name': 'Entrepreneur', 'type': 'SoleProprietor', 'founderIds': [fid]}
            req('POST', '/api/clients', 400, ip)
            ip_client = req('POST', '/api/clients', 201, ip | {'founderIds': []})[0]
            req('PUT', f'/api/clients/{cid}', 204, body | {'name': 'Updated Company'})
            updated = req('GET', f'/api/clients/{cid}', 200)[0]
            assert updated['createdAt'] == created_at and updated['updatedAt'] > client['updatedAt']
            req('PUT', f'/api/founders/{fid}', 204, founder_body | {'fullName': 'Updated Founder'})
            assert req('GET', f'/api/founders/{fid}', 200)[0]['createdAt'] == founder['createdAt']
            assert len(req('GET', '/api/founders', 200)[0]) == 1
            for entity, item in [('clients', body), ('founders', founder_body)]:
                req('GET', f'/api/{entity}/999999', 404)
                req('PUT', f'/api/{entity}/999999', 404, item)
                req('DELETE', f'/api/{entity}/999999', 404)
            process.terminate()
            process.wait(timeout=10)
            process = start(log)
            assert req('GET', f'/api/clients/{cid}', 200)[0]['founders'][0]['fullName'] == 'Updated Founder'
            req('DELETE', f'/api/clients/{cid}', 204)
            req('GET', f'/api/founders/{fid}', 200)
            req('DELETE', f'/api/founders/{fid}', 204)
            req('DELETE', '/api/clients/' + str(ip_client['id']), 204)
            assert req('GET', '/api/clients', 200)[0] == []
            assert req('GET', '/api/founders', 200)[0] == []
            process.terminate()
            process.wait(timeout=10)
            process = None
finally:
    if process is not None and process.poll() is None:
        process.terminate()
        process.wait(timeout=10)
    # This database name is generated here and never accepts user input.
    assert re.fullmatch(r'AspnetHomework_Test_[0-9a-f]{32}', DATABASE)
    query = f"IF DB_ID(N'{DATABASE}') IS NOT NULL BEGIN ALTER DATABASE [{DATABASE}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{DATABASE}]; END"
    subprocess.run([SQLCMD, '-S', SERVER, '-E', '-C', '-b', '-Q', query], check=True, capture_output=True)
print(f'PASS: {checks} HTTP checks; CRUD, unique INN, client types, links, UTC timestamps, Swagger and SQL persistence verified.')
