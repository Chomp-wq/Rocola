################################################################################
#
# ntfsprogs-plus: ntfsck (revisar y arreglar un NTFS desde Linux)  [BORRADOR 5-12-2026, sin commit]
#
# Version probada: el commit 3fe8904 (ntfs-next, 26-8-2026; 1.0.0 + 203 commits), el que se probo en la maquina de pruebas y en QEMU con
# el nucleo 6.12.47 y BusyBox 1.37.0 de la rocola. La etiqueta 1.0.0 (10-12-2025) NO se probo.
# Sin dependencias: libgcrypt y gnutls (cifrado) y libblkid (solo mkntfs) son opcionales y aqui no se piden.
#
################################################################################

NTFSPROGS_PLUS_VERSION = 3fe890434082973aa98fd441d65ae84e5d6e5fc8
NTFSPROGS_PLUS_SITE = $(call github,ntfsprogs-plus,ntfsprogs-plus,$(NTFSPROGS_PLUS_VERSION))
NTFSPROGS_PLUS_LICENSE = GPL-2.0+, LGPL-2.0+ (libntfs)
NTFSPROGS_PLUS_LICENSE_FILES = COPYING COPYING.LIB

# El repositorio no trae «configure»: hay que hacer autoreconf. Su configure.ac llama a AM_PATH_LIBGCRYPT, que solo existe si libgcrypt
# esta instalado (con autoreconf el macro no esta y falla): se le da un macro vacio que ejecuta la rama «no hay libgcrypt»
# (probado: configura y compila sin libgcrypt, gnutls ni libblkid).
NTFSPROGS_PLUS_AUTORECONF = YES
NTFSPROGS_PLUS_DEPENDENCIES = host-pkgconf
NTFSPROGS_PLUS_CONF_OPTS = --disable-ldconfig --disable-static

define NTFSPROGS_PLUS_STUB_LIBGCRYPT
	mkdir -p $(@D)/m4
	echo 'AC_DEFUN([AM_PATH_LIBGCRYPT], [$$3])' > $(@D)/m4/stub-libgcrypt.m4
endef
NTFSPROGS_PLUS_PRE_CONFIGURE_HOOKS += NTFSPROGS_PLUS_STUB_LIBGCRYPT

# solo libntfs (se enlaza dentro del programa) y ntfsck
define NTFSPROGS_PLUS_BUILD_CMDS
	$(TARGET_MAKE_ENV) $(MAKE) -C $(@D)/libntfs
	$(TARGET_MAKE_ENV) $(MAKE) -C $(@D)/src ntfsck
endef

define NTFSPROGS_PLUS_INSTALL_TARGET_CMDS
	$(INSTALL) -D -m 0755 $(@D)/src/ntfsck $(TARGET_DIR)/usr/sbin/ntfsck
endef

$(eval $(autotools-package))
