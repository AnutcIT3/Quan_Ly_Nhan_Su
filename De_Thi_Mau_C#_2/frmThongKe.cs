using De_Thi_Mau_C__2.Classes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SqlClient;
using Excel = Microsoft.Office.Interop.Excel;
using System.Windows.Forms;

namespace De_Thi_Mau_C__2
{
    public partial class frmThongKe : Form
    {
        private readonly DataProcesser dp = new DataProcesser();
        private readonly Function fn = new Function();
        public frmThongKe()
        {
            InitializeComponent();
        }
        public static double TinhLuong(double heSoLuong)
        {
            double phuCap = 0;
            if (heSoLuong >= 4.0)
                phuCap = 1000000;
            else if (heSoLuong >= 3.0)
                phuCap = 700000;
            else
                phuCap = 500000;

            return heSoLuong * 2340000 + phuCap;
        }

        private void frmThongKe_Load(object sender, EventArgs e)
        {
            fn.FillCombox(cboPhongBan, dp.DocBang("SELECT MaPB, TenPB FROM PhongBan"), "TenPB", "MaPB");


        }

        private void btnTimKiem_Click(object sender, EventArgs e)
        {
            string maPB = cboPhongBan.SelectedValue.ToString();
            string sql = @"SELECT nv.MaNV, nv.HoTen, 
                                  CASE WHEN nv.GioiTinh = 1 THEN N'Nam' ELSE N'Nữ' END AS GioiTinh, 
                                  nv.NgaySinh, pb.TenPB, nv.HeSoLuong, nv.NgayVaoLam
                           FROM NhanVien nv
                           JOIN PhongBan pb ON nv.MaPB = pb.MaPB
                           WHERE nv.MaPB = @MaPB";
            DataTable dt = dp.DocBang(sql, new SqlParameter(@"MaPB", maPB));
            if (dt.Rows.Count == 0)
            {
                dgvThongKe.DataSource = null;
                lblSoNhanVien.Text = "Số nhân viên: 0";
                lblTongluong.Text = "Tổng lương: 0";
                MessageBox.Show("Không tìm thấy dữ liệu", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            dt.Columns.Add("Luong", typeof(double));
            double tongLuong = 0;
            foreach (DataRow row in dt.Rows)
            {
                double luong = TinhLuong(Convert.ToDouble(row["HeSoLuong"]));
                row["Luong"] = luong;
                tongLuong += luong;
            }

            dgvThongKe.DataSource = dt;
            dgvThongKe.Columns["Luong"].DefaultCellStyle.Format = "N0";
            dgvThongKe.Columns["Luong"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            lblSoNhanVien.Text = $"Số nhân viên: {dt.Rows.Count}";
            lblTongluong.Text = $"Tổng lương: {tongLuong:N0} đ";

        }

        private void btnXuatBaoCao_Click(object sender, EventArgs e)
        {
            if (dgvThongKe.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất báo cáo!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Excel.Application exApp = new Excel.Application();
            Excel.Workbook exBook = exApp.Workbooks.Add(Excel.XlWBATemplate.xlWBATWorksheet);
            Excel.Worksheet exSheet = (Excel.Worksheet)exBook.Worksheets[1];

            // Tiêu đề
            Excel.Range title = exSheet.Range["A1:H1"];
            title.Merge();
            title.Value = "BẢNG LƯƠNG NHÂN VIÊN";
            title.Font.Size = 16;
            title.Font.Bold = true;
            title.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;

            // Tiêu đề cột
            int rowHeader = 3;
            for (int i = 0; i < dgvThongKe.Columns.Count; i++)
            {
                exSheet.Cells[rowHeader, i + 1] = dgvThongKe.Columns[i].HeaderText;
                exSheet.Cells[rowHeader, i + 1].Font.Bold = true;
            }

            // Đổ dữ liệu từ DataGridView
            double tongLuong = 0;
            for (int i = 0; i < dgvThongKe.Rows.Count; i++)
            {
                for (int j = 0; j < dgvThongKe.Columns.Count; j++)
                {
                    exSheet.Cells[i + 4, j + 1] = dgvThongKe.Rows[i].Cells[j].Value?.ToString();
                }
                tongLuong += Convert.ToDouble(dgvThongKe.Rows[i].Cells["Luong"].Value);
            }

            // Dòng tổng cộng
            int lastRow = dgvThongKe.Rows.Count + 4;
            exSheet.Cells[lastRow, 7] = "Tổng lương:";
            exSheet.Cells[lastRow, 7].Font.Bold = true;
            exSheet.Cells[lastRow, 8] = tongLuong;
            exSheet.Cells[lastRow, 8].NumberFormat = "#,##0";
            exSheet.Cells[lastRow, 8].Font.Bold = true;

            exSheet.Columns.AutoFit();
            exApp.Visible = true;
        }

        private void btnDong_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Bạn có muốn thoát không?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                this.Close();
            }
        }
    }
}
