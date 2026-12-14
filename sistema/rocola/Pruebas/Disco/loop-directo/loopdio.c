// (la 55, SF1 / B11) loopdio /dev/loopN [0|1]: pone (o quita) la E/S directa de un dispositivo loop (LOOP_SET_DIRECT_IO) y dice cuantos flags quedaron
// (LO_FLAGS_DIRECT_IO = 16). Solo para la prueba de QEMU; la rocola hace lo mismo desde RocolaOs.LoopDirecto.cs.
#include <fcntl.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <errno.h>
#include <sys/ioctl.h>
#include <linux/loop.h>
int main(int c, char **v) {
	if (c < 2) return 2;
	int fd = open(v[1], O_RDWR); if (fd < 0) { perror("open"); return 1; }
	int val = c > 2 ? atoi(v[2]) : 1;
	int r = ioctl(fd, LOOP_SET_DIRECT_IO, (unsigned long)val);
	int e = errno;
	struct loop_info64 li; memset(&li, 0, sizeof li);
	int g = ioctl(fd, LOOP_GET_STATUS64, &li);
	printf("%s: SET_DIRECT_IO(%d)=%d%s%s; flags=%u (%s)\n", v[1], val, r, r ? " errno=" : "", r ? strerror(e) : "", g == 0 ? li.lo_flags : 0xffffffffu, g == 0 && (li.lo_flags & 16) ? "directo" : "con cache");
	return r ? 1 : 0;
}
