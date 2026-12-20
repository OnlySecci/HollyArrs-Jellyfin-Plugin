"""Create the versioned Jellyfin package and update the catalog after a Release build."""
import hashlib
import json
import re
import zipfile
from datetime import datetime, timezone
from pathlib import Path

meta = dict(re.findall(r'^([a-zA-Z]+): "([^"]*)"$', Path('build.yaml').read_text(), re.M))
version = meta['version']
assert f'<Version>{version}</Version>' in Path('Jellyfin.Plugin.HolyArrs.csproj').read_text()
root = f"https://raw.githubusercontent.com/{meta['owner']}/HollyArrs-Jellyfin-Plugin/main"
package = Path(f'packages/HolyArrs-{version}.zip')
package.parent.mkdir(exist_ok=True)
dll = Path('bin/Release/net10.0/Jellyfin.Plugin.HolyArrs.dll')
with zipfile.ZipFile(package, 'w') as archive:
    archive.writestr(zipfile.ZipInfo(dll.name), dll.read_bytes(), compress_type=zipfile.ZIP_DEFLATED)
entry = {key:meta[key] for key in ('guid','name','description','overview','owner','category')}
entry['imageUrl'] = f'{root}/thumb.png'
manifest = Path('manifest.json')
previous = json.loads(manifest.read_text())[0]['versions'] if manifest.exists() else []
entry['versions'] = [dict(version=version, targetAbi=meta['targetAbi'], changelog=meta['changelog'],
                          sourceUrl=f'{root}/{package}', checksum=hashlib.md5(package.read_bytes(),usedforsecurity=False).hexdigest(),
                          timestamp=datetime.now(timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'))]
entry['versions'].extend(v for v in previous if v['version'] != version)
manifest.write_text(json.dumps([entry], indent=2, ensure_ascii=False)+'\n')
