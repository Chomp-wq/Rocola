################################################################################
#
# ntfsprogs-plus: ntfsck (revisar y arreglar un NTFS desde Linux)
#
# (la 55, B21) Del borrador de sistema/rocola/Pruebas/Disco/ntfsck-borrador (5-12-2026). Version: el commit 3fe8904 (26-8-2026; 1.0.0 + 203
# commits), el que se probo alli y en sistema/rocola/Pruebas/fondo-sistema con el nucleo 6.12.47 y BusyBox 1.37.0 de la rocola.
# Se baja con git (no con el tar de GitHub del borrador): Buildroot arma el tar el mismo (siempre igual, «-git4») y asi el hash de abajo se
# calculo aqui con la misma descarga de Buildroot 2026.02.3 (el tar de codeload.github.com no se podia bajar para calcularlo).
# Sin dependencias: libgcrypt y gnutls (cifrado) y libblkid (solo mkntfs) son opcionales y aqui no se piden.
#
################################################################################

NTFSPROGS_PLUS_VERSION = 3fe890434082973aa98fd441d65ae84e5d6e5fc8
NTFSPROGS_PLUS_SITE = https://github.com/ntfsprogs-plus/ntfsprogs-plus.git
NTFSPROGS_PLUS_SITE_METHOD = git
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
