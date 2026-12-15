# Lee el QR del encargado: N y los bits (hex, renglon por renglon) -> PNG -> lo que dice (con el lector de QR de OpenCV, que no es el generador de la rocola)
import sys, cv2, numpy as np
n = int(sys.argv[1]); h = bytes.fromhex(sys.argv[2]); m = n + 8; e = 8
im = np.full((m * e, m * e), 255, np.uint8)
for k in range(n * n):
    if h[k >> 3] & (0x80 >> (k & 7)):
        y, x = divmod(k, n); im[(y + 4) * e:(y + 5) * e, (x + 4) * e:(x + 5) * e] = 0
if len(sys.argv) > 3: cv2.imwrite(sys.argv[3], im)
t, _, _ = cv2.QRCodeDetector().detectAndDecode(im)
print(t)
