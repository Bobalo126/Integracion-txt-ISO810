using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace Integración_txt
{
    public partial class Form1 : Form
    {
        public const string RNC = "10198765432";
        string connectionString = "Server=localhost;Database=NominaDB;Trusted_Connection=True;;Encrypt=False;";
        DateTimePicker dtp = new DateTimePicker();

        public Form1()
        {
            InitializeComponent();
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            CargarEmpleados();
        }
        private void CargarEmpleados()
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = "SELECT CedulaEmpleado, Nombre, SalarioCotizable FROM Empleados;";
                SqlDataAdapter sqlDataAdapter = new SqlDataAdapter(query, con);
                DataTable dt = new DataTable();
                sqlDataAdapter.Fill(dt);

                dt.Columns.Add("Movimiento",  typeof(string));
                foreach (DataRow row in dt.Rows)
                {
                    row["Movimiento"] = "C";
                }

                dt.Columns.Add("FechaMovimiento", typeof(DateTime));
                
                foreach (DataRow row in dt.Rows)
                {
                    row["FechaMovimiento"] = DBNull.Value;
                }

                dataGridMain.DataSource = dt;
                dataGridMain.Columns["FechaMovimiento"].Width = 300;

                if (dataGridMain.Columns.Contains("Movimiento"))
                {
                    int index = dataGridMain.Columns["Movimiento"].Index;
                    dataGridMain.Columns.Remove("Movimiento");

                    DataGridViewComboBoxColumn comboCol = new DataGridViewComboBoxColumn();
                    comboCol.DataPropertyName = "Movimiento";
                    comboCol.HeaderText = "Movimiento";
                    comboCol.Items.AddRange("C", "V", "B");
                    comboCol.Name = "Movimiento";

                    dataGridMain.Columns.Insert(index, comboCol);
                }

                dataGridMain.Controls.Add(dtp);
                dtp.Visible = false;

                dataGridMain.CellBeginEdit += (s, e) =>
                {
                    if (dataGridMain.Columns[e.ColumnIndex].Name == "FechaMovimiento")
                    {
                        Rectangle rect = dataGridMain.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true);
                        dtp.Size = new Size(rect.Width, rect.Height);
                        dtp.Location = rect.Location;
                        dtp.Visible = true;

                        if (dataGridMain.Rows[e.RowIndex].Cells[e.ColumnIndex].Value != DBNull.Value)
                            dtp.Value = Convert.ToDateTime(dataGridMain.Rows[e.RowIndex].Cells[e.ColumnIndex].Value);
                        else
                            dtp.Value = DateTime.Now;
                    }
                    else
                    {
                        dtp.Visible = false;
                    }
                };

                dtp.CloseUp += (s, e) =>
                {
                    dataGridMain.CurrentCell.Value = dtp.Value;
                    dtp.Visible = false;
                };
            }
        }

        private void generarNomina_Click(object sender, EventArgs e)
        {
            string fechaHoy = DateTime.Now.ToString("dd/MM/yyyy");
            DataTable dataTable = (DataTable)dataGridMain.DataSource;
            string projectPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\");
            string folderPath = Path.Combine(projectPath, "Nominas");
            Directory.CreateDirectory(folderPath);
            string fileName = $"Nomina_{DateTime.Now:dd-MM-yy_HH-mm}.txt";
            string filePath = Path.Combine(folderPath, fileName);

            using (StreamWriter streamWriter = new StreamWriter(filePath))
            {
                streamWriter.WriteLine($"E|{RNC}|{fechaHoy}");
                decimal total = 0;
                int cantidad = 0;

                foreach (DataRow row in dataTable.Rows)
                {
                    string cedula = row["CedulaEmpleado"].ToString();
                    decimal salario = Convert.ToDecimal(row["SalarioCotizable"]);
                    string movimiento = row["Movimiento"].ToString();

                    string detalle = $"D|{cedula}|{salario:F2}|{movimiento}|";

                    if (movimiento == "V" || movimiento == "B")
                    {
                        if (row["FechaMovimiento"] != DBNull.Value)
                        {
                            DateTime fechaMov = Convert.ToDateTime(row["FechaMovimiento"]);
                            detalle += fechaMov.ToString("dd/MM/yyyy");
                        }
                        else
                        {
                            detalle += DateTime.Now.ToString("dd/MM/yyyy");
                        }
                    }
                    streamWriter.WriteLine(detalle);
                    total += salario;
                    cantidad++;
                }
                streamWriter.WriteLine($"S|{cantidad}|{total:F2}");

                MessageBox.Show("Archivo TXT generado en: " + filePath);
            }
        }
    }
}
