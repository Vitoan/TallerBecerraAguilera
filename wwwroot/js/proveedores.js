const app = Vue.createApp({
    data() {
        return {
            proveedor: [],
            filtro: '',
            nuevo: { id: 0, nombre: '', contacto: '', telefono: '', condicionesCompra: '' },
            editando: false,
            eliminando: false,
            guardando: false,
            mensaje: '',
            tipoMensaje: 'ok'
        };
    },
    computed: {
        proveedoresFiltrados() {
            const q = this.filtro.trim().toLowerCase();
            if (!q) return this.proveedor;
            return this.proveedor.filter(p =>
                (p.nombre || '').toLowerCase().includes(q) ||
                (p.contacto || '').toLowerCase().includes(q) ||
                (p.telefono || '').toLowerCase().includes(q)
            );
        },
        errores() {
            const e = {};
            if (!this.nuevo.nombre || !this.nuevo.nombre.trim()) {
                e.nombre = 'El nombre es obligatorio.';
            }
            return e;
        }
    },
    mounted() {
        const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
        if (tokenInput) {
            axios.defaults.headers.common['RequestVerificationToken'] = tokenInput.value;
        }
        this.cargarProveedores();
    },
    methods: {
        mostrarMensaje(texto, tipo = 'ok') {
            this.mensaje = texto;
            this.tipoMensaje = tipo;
        },
        cargarProveedores() {
            axios.get('/Proveedor/GetAll')
                .then(res => { this.proveedor = res.data; })
                .catch(err => {
                    console.error('Error cargando proveedores:', err);
                    this.mostrarMensaje('No se pudieron cargar los proveedores.', 'error');
                });
        },
        guardarProveedor() {
            if (this.guardando) return;
            if (this.errores.nombre) {
                this.mostrarMensaje(this.errores.nombre, 'error');
                return;
            }

            const url = this.editando ? '/Proveedor/Update' : '/Proveedor/Add';
            const fueEdicion = this.editando;
            this.guardando = true;

            axios.post(url, this.nuevo)
                .then(() => {
                    this.cancelarEdicion();
                    this.cargarProveedores();
                    this.mostrarMensaje(fueEdicion ? 'Proveedor actualizado correctamente.' : 'Proveedor agregado correctamente.', 'ok');
                })
                .catch(err => {
                    console.error(err);
                    this.mostrarMensaje(err.response?.data || 'Ocurrió un error al guardar.', 'error');
                })
                .finally(() => {
                    this.guardando = false;
                });
        },
        editarProveedor(p) {
            this.nuevo = { ...p };
            this.editando = true;
            this.eliminando = false;
            this.mensaje = '';
        },
        eliminarProveedor(p) {
            this.nuevo = { ...p };
            this.eliminando = true;
            this.editando = false;
            this.mensaje = '';
        },
        confirmarEliminacion() {
            if (this.guardando) return;
            this.guardando = true;

            axios.post('/Proveedor/Delete', { id: this.nuevo.id })
                .then(() => {
                    this.cancelarEdicion();
                    this.cargarProveedores();
                    this.mostrarMensaje('Proveedor eliminado correctamente.', 'ok');
                })
                .catch(err => {
                    this.mostrarMensaje(err.response?.data || 'Error al eliminar.', 'error');
                })
                .finally(() => {
                    this.guardando = false;
                });
        },
        cancelarEdicion() {
            this.nuevo = { id: 0, nombre: '', contacto: '', telefono: '', condicionesCompra: '' };
            this.editando = false;
            this.eliminando = false;
        },
        cancelarEliminacion() {
            this.cancelarEdicion();
        }
    }
});

app.mount('#vue-proveedor');
