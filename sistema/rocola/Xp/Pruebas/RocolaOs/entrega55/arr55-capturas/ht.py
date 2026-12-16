import sys, urllib.request, urllib.error
m, u = sys.argv[1], sys.argv[2]
try:
    r = urllib.request.urlopen(urllib.request.Request(u, method=m, data=b"" if m == "POST" else None), timeout=10)
    sys.stdout.write(r.read().decode("utf-8", "replace"))
except urllib.error.HTTPError as e:
    sys.stdout.write(e.read().decode('utf-8','replace'))
except Exception as e:
    sys.exit(1)
