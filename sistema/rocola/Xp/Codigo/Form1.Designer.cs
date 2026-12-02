namespace Rocola
{
    partial class Form1
    {
        /// <summary>
        /// Variable del diseñador necesaria.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Limpiar los recursos que se estén usando.
        /// </summary>
        /// <param name="disposing">true si los recursos administrados se deben desechar; false en caso contrario.</param>
        private void Dispose(bool disposing)   // EN LINUX: protected override void Dispose(bool disposing): no sobrescribe nada; su ventana la llama al desecharse (Dispose() de la rocola, Nativo/Form1.Ventana.cs, o al cerrarse)
        {
            if (disposing) DetieneVigiaFoco();
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            ventana.DesechaLoSuyo(disposing);   // EN LINUX: base.Dispose(disposing): lo de la ventana (se destruye, con sus vistas), despues de lo de la rocola
        }

        #region Código generado por el Diseñador de Windows Forms

        #endregion
    }
}

