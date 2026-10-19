import os, subprocess, sys, tempfile
# Soket zincirini tek komutla çalıştırır (proje kökünden): el algılama -> soketler -> 8 yön -> aşağı kalkan.
# Kareler değişmediyse yeterlidir; sonra Unity'de Tools > Shards > Rebuild Character Sockets.
# Kullanım: python Tools/character_pipeline/rebuild_sockets.py
here = os.path.dirname(os.path.abspath(__file__))
root = os.path.abspath(os.path.join(here, '..', '..'))
body = os.path.join(root, 'Assets', '_Project', 'Art', 'Characters', 'Body')
out = os.path.join(root, 'Assets', '_Project', 'Data', 'Characters', 'body_sockets.json')
tmp = tempfile.mkdtemp()
hands, sockets = os.path.join(tmp, 'hands.json'), os.path.join(tmp, 'sockets.json')
for script, args in (('hands.py', [body, hands]), ('sockets.py', [hands, sockets]),
                     ('export_sockets.py', [sockets, body, out]), ('south_block.py', [body, out])):
    subprocess.run([sys.executable, os.path.join(here, script)] + args, check=True)
print('tamam:', out)
