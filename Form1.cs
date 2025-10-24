using MySql.Data.MySqlClient;
using QRCoder;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Xml.Linq;


namespace Point_of_sale_system
    
{

    public partial class Form1 : Form
    {
        decimal totalAmount = 0;
        MySqlConnection conn = new MySqlConnection("server=localhost;user id=root;password=;database=pos_db;");

        public Form1()
        {
            InitializeComponent();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            string priceText = txtPrice.Text.Trim();
            string barcode = txtBarcode.Text.Trim();
            string quantityText = txtQuantity.Text.Trim();

            if (name == "" || priceText == "" || barcode == "" || quantityText == "")
            {
                lblResult.Text = "Please fill all fields.";
                return;
            }

            if (!decimal.TryParse(priceText, out decimal price) || !int.TryParse(quantityText, out int quantity))
            {
                lblResult.Text = "Invalid price or quantity.";
                return;
            }

            try
            {
                using (MySqlConnection conn = new MySqlConnection("server=localhost;user id=root;password=;database=pos_db;"))
                {
                    conn.Open();
                    string query = "INSERT INTO products (name, price, barcode, quantity) VALUES (@name, @price, @barcode, @quantity)";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@price", price);
                    cmd.Parameters.AddWithValue("@barcode", barcode);
                    cmd.Parameters.AddWithValue("@quantity", quantity);
                    cmd.ExecuteNonQuery();
                }

                lblResult.Text = $"Product added: {name} ({barcode})";
            }
            catch (Exception ex)
            {
                lblResult.Text = "Error: " + ex.Message;
            }
        }


       private void txtScan_KeyDown(object sender, KeyEventArgs e)
{
    if (e.KeyCode == Keys.Enter)
    {
        string barcode = txtScan.Text.Trim();

        if (string.IsNullOrEmpty(barcode))
            return;

        try
        {
            using (MySqlConnection conn = new MySqlConnection("server=localhost;database=pos_db;uid=root;pwd=;"))
            {
                conn.Open();

                // Get product info
                string query = "SELECT name, price, quantity FROM products WHERE barcode = @barcode";
                MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@barcode", barcode);

                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string name = reader["name"].ToString();
                        decimal price = Convert.ToDecimal(reader["price"]);
                        int quantity = Convert.ToInt32(reader["quantity"]);
                        reader.Close(); // close reader before doing update

                        if (quantity > 0)
                        {
                            // Deduct 1 from stock
                            int newQuantity = quantity - 1;
                            string updateQuery = "UPDATE products SET quantity = @newQty WHERE barcode = @barcode";
                            MySqlCommand updateCmd = new MySqlCommand(updateQuery, conn);
                            updateCmd.Parameters.AddWithValue("@newQty", newQuantity);
                            updateCmd.Parameters.AddWithValue("@barcode", barcode);
                            updateCmd.ExecuteNonQuery();

                            // Add to DataGridView
                            dgvItems.Rows.Add(barcode, name, price.ToString("0.00"), newQuantity);

                            // Update total
                            totalAmount += price;
                            lblTotal.Text = "Total: ₱" + totalAmount.ToString("0.00");
                        }
                        else
                        {
                            MessageBox.Show("Out of stock!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Item not found!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

                txtScan.Clear();
                txtScan.Focus();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }
}


        private void Form1_Load(object sender, EventArgs e)
        {
            dgvItems.Columns.Add("barcode", "Barcode");
            dgvItems.Columns.Add("name", "Product Name");
            dgvItems.Columns.Add("price", "Price");
            dgvItems.Columns.Add("remaining", "Remaining");

            lblTotal.Text = "0.00";
        }

        private void btnComputeChange_Click(object sender, EventArgs e)
        {
            if (!decimal.TryParse(txtPaid.Text.Trim(), out decimal amountPaid))
            {
                MessageBox.Show("Please enter a valid amount paid.");
                return;
            }

            if (amountPaid < totalAmount)
            {
                MessageBox.Show("Amount paid is less than total!");
                return;
            }

            decimal change = amountPaid - totalAmount;
            lblChange.Text = "Change: ₱" + change.ToString("0.00");

            // Optional: Reset for new transaction
            dgvItems.Rows.Clear();
            totalAmount = 0;
            lblTotal.Text = "Total: ₱0.00";
            txtPaid.Clear();
            txtScan.Focus();
        }
    }
}
