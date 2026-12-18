using De_Thi_Mau_C__2.Classes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace De_Thi_Mau_C__2
{
    public partial class frmQuanLyNhanVien : Form
    {
        private readonly DataProcesser dp = new DataProcesser();
        private readonly Function fn = new Function();
        public frmQuanLyNhanVien()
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
        private void LoadDataGridView()
        {
            string sql = @"SELECT nv.MaNV, nv.HoTen, 
                                  CASE WHEN nv.GioiTinh = 1 THEN N'Nam' ELSE N'Nữ' END AS GioiTinh, 
                                  nv.NgaySinh, pb.TenPB, nv.HeSoLuong, nv.NgayVaoLam
                           FROM NhanVien nv
                           JOIN PhongBan pb ON nv.MaPB = pb.MaPB";
            DataTable dt = dp.DocBang(sql);
            dt.Columns.Add("Luong", typeof(double));
            foreach(DataRow row in dt.Rows)
            {
                double hsl = Convert.ToDouble(row["HeSoLuong"]);
                row["Luong"] = TinhLuong(hsl);
            }
            dgvNhanVien.DataSource = dt;

            dgvNhanVien.Columns["MaNV"].HeaderText = "Mã NV";
            dgvNhanVien.Columns["HoTen"].HeaderText = "Họ tên";
            dgvNhanVien.Columns["GioiTinh"].HeaderText = "Giới tính";
            dgvNhanVien.Columns["NgaySinh"].HeaderText = "Ngày sinh";
            dgvNhanVien.Columns["TenPB"].HeaderText = "Phòng ban";
            dgvNhanVien.Columns["HeSoLuong"].HeaderText = "Hệ số lương";
            dgvNhanVien.Columns["NgayVaoLam"].HeaderText = "Ngày vào làm";
            dgvNhanVien.Columns["Luong"].HeaderText = "Lương";

            // Định dạng cột Lương: có dấu phân cách hàng nghìn, căn phải
            dgvNhanVien.Columns["Luong"].DefaultCellStyle.Format = "N0";
            dgvNhanVien.Columns["Luong"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void frmQuanLyNhanVien_Load(object sender, EventArgs e)
        {
            fn.FillCombox(cboPhongBan, dp.DocBang("SELECT MaPB, TenPB FROM PhongBan"), "TenPB", "MaPB");

            LoadDataGridView();
        }

        private void dgvNhanVien_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if(e.RowIndex < 0 || dgvNhanVien.CurrentRow == null) return;
            txtMaNV.Text = dgvNhanVien.CurrentRow.Cells["MaNV"].Value.ToString();
            txtHoTen.Text = dgvNhanVien.CurrentRow.Cells["HoTen"].Value.ToString();

            string GioiTinh = dgvNhanVien.CurrentRow.Cells["GioiTinh"].Value.ToString();
            if(GioiTinh == "Nam") rdoNam.Checked = true;
            else rdoNu.Checked = true;

            dtpNgaySinh.Value = Convert.ToDateTime(dgvNhanVien.CurrentRow.Cells["NgaySinh"].Value);
            cboPhongBan.Text = dgvNhanVien.CurrentRow.Cells["TenPB"].Value.ToString();
            txtHeSoLuong.Text = dgvNhanVien.CurrentRow.Cells["HeSoLuong"].Value.ToString();
            dtpNgayVaoLam.Value = Convert.ToDateTime(dgvNhanVien.CurrentRow.Cells["NgayVaoLam"].Value);
        }

        private void btnThem_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtMaNV.Text)||
                string.IsNullOrEmpty(txtHoTen.Text)||
                string.IsNullOrEmpty(txtHeSoLuong.Text)||
                (!rdoNam.Checked && !rdoNu.Checked))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMaNV.Focus();
                return;
            }
            string maNV = txtMaNV.Text.Trim();
            if (!Regex.IsMatch(maNV, @"^NV\d{3}$"))
            {
                MessageBox.Show("Mã NV phải có định dạng 'NV' kèm 3 chữ số (Ví dụ: NV001)!", "Lỗi định dạng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMaNV.Focus();
                return;
            }

            // 3. Kiểm tra Hệ số lương trong khoảng 2.34 - 8.0
            if (!double.TryParse(txtHeSoLuong.Text.Trim(), out double hsl) || hsl < 2.34 || hsl > 8.0)
            {
                MessageBox.Show("Hệ số lương phải là số trong khoảng từ 2.34 đến 8.0!", "Lỗi dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHeSoLuong.Focus();
                return;
            }

            // 4. Kiểm tra trùng Mã NV
            DataTable dtCheck = dp.DocBang("SELECT MaNV FROM NhanVien WHERE MaNV = @MaNV", new SqlParameter("@MaNV", maNV));
            if (dtCheck.Rows.Count > 0)
            {
                MessageBox.Show("Mã nhân viên này đã tồn tại!", "Trùng mã", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtMaNV.Focus();
                return;
            }
            bool GioiTinh = rdoNam.Checked;
            string sqlInsert = @"INSERT INTO NhanVien (MaNV, HoTen, GioiTinh, NgaySinh, MaPB, HeSoLuong, NgayVaoLam) 
                                 VALUES (@MaNV, @HoTen, @GioiTinh, @NgaySinh, @MaPB, @HeSoLuong, @NgayVaoLam)";
            dp.CapNhat(sqlInsert,
               new SqlParameter("@MaNV", maNV),
               new SqlParameter("@HoTen", txtHoTen.Text.Trim()),
               new SqlParameter("@GioiTinh", GioiTinh),
               new SqlParameter("@NgaySinh", dtpNgaySinh.Value.Date),
               new SqlParameter("@MaPB", cboPhongBan.SelectedValue.ToString()),
               new SqlParameter("@HeSoLuong", hsl),
               new SqlParameter("@NgayVaoLam", dtpNgayVaoLam.Value.Date)
           );
            LoadDataGridView();
            MessageBox.Show("Thêm nhân viên thành công!", "Thông báo", MessageBoxButtons.OK,MessageBoxIcon.Information);
        }

        private void btnThoat_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Bạn có muốn thoát không?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                this.Close();
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            if(dgvNhanVien.CurrentRow == null)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên cần xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string maNV = dgvNhanVien.CurrentRow.Cells["MaNV"].Value.ToString();
            if(MessageBox.Show($"Bạn có chắc chắn muốn xóa nhân viên {maNV} không?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                dp.CapNhat("DELETE FROM NhanVien WHERE MaNV = @MaNV", new SqlParameter("MaNV", maNV));
                LoadDataGridView();
                MessageBox.Show("Đã xóa nhân viên!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnThongKe_Click(object sender, EventArgs e)
        {
            frmThongKe f = new frmThongKe();
            f.ShowDialog();
        }
    }
}
