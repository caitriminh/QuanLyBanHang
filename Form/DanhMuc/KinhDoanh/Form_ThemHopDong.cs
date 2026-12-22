using DevExpress.XtraEditors;
using SimpleBroker;
using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using VisualStudio2019.Class;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace VisualStudio2019.Form
{
    public partial class Form_ThemHopDong : XtraForm
    {
        public Form_ThemHopDong()
        {
            InitializeComponent();          
        }

        private void Form_Khachhang_Load(object sender, EventArgs e)
        {
            GetKhachHang();
        }

        public  void GetKhachHang()        {
           
            var lstDoiTac = ExecSQL.ExecProcedureDataAsDataTable("sp_KhachHangSelect");
            cboKhachHang.Properties.DataSource = lstDoiTac;
            cboKhachHang.Properties.DisplayMember = "TenKhachHang";
            cboKhachHang.Properties.ValueMember = "ID";           
        }

        private void btnDong_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (cboKhachHang.EditValue ==null)
            {
                XtraMessageBox.Show("Vui lòng nhập vào tên khách hàng.", "Cảnh Báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cboKhachHang.Focus();
                return;
            }
          
            if (Form_Template.intIDMaKH > 0) //Update khách hàng
            {
                var data = ExecSQL.ExecProcedureDataFistOrDefault<Status>("sp_UpdateKhachHang", new
                {
                    //ID = Form_Template.intIDMaKH,
                    //TenKhachHang = txtTenKH.Text,
                    //DiaChi = txtDiaChi.Text,
                    //DiaChi2 = txtDiaChi2.Text,
                    //DienThoai1 = txtDT1.Text,
                    //DienThoai2 = txtDT2.Text,
                    //EmailKH = txtEmail.Text,
                    //MaSoThue = txtMST.Text,
                    //Ghichu = txtGhiChu.Text,
                    //Nhomkhachhang = Convert.ToInt16(cboNhomDoiTac.EditValue),
                    //NguoiSua = Form_Template.TaiKhoanLogin.ToUpper(),
                    //MaNVSale = Convert.ToInt32(cboNhanVien.EditValue),
                    //NguoiDaiDien=TxtNguoiDaiDien.Text,
                    //SoDTNguoiDaiDien=TxtSoDTNuoiDaiDien.Text,
                    //ChucVu=TxtChucVu.Text,
                    //NguoiLienHe=TxtNguoiLienHe.Text,
                    //SoDTNguoiLienHe=TxtSoDTNguoiLienHe.Text
                }); ;
                if (data.errcode == 1)
                {
                    //Gửi dữ liệu
                    var msgBroker = new MessageBroker
                    {
                        data = DateTime.Now.ToString(CultureInfo.InvariantCulture),
                        task = "them_khachhang"
                    };
                    msgBroker.Publish();
                    XtraMessageBox.Show(data.errmsg, "Thông Báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Close();
                }
                else
                {
                    XtraMessageBox.Show(data.errmsg, "Cảnh Báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else //Thêm mới khách hàng
            {
                var data = ExecSQL.ExecProcedureDataFistOrDefault<Status>("spCreateContract", new
                {
                    MaKH = Convert.ToInt32(cboKhachHang.EditValue),
                    ContractNo = TxtContractNo.Text,
                    ContractDate = DteContractDate.EditValue,                   
                    Note = TxtNote.Text,
                    CreatedBy = Form_Template.TaiKhoanLogin.ToUpper()
                });
                if (data.errcode == 1)
                {
                    //Gửi dữ liệu
                    var msgBroker = new MessageBroker
                    {
                        data = DateTime.Now.ToString(CultureInfo.InvariantCulture),
                        task = "them_hopdong"
                    };
                    msgBroker.Publish();
                    XtraMessageBox.Show(data.errmsg, "Thông Báo", MessageBoxButtons.OK, MessageBoxIcon.Information);                 
                }
                else
                {
                    XtraMessageBox.Show(data.errmsg, "Cảnh Báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            
        }

      
        private void Form_ThemHopDong_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Enter:
                    btnLuu_Click(sender, e);
                    break;
                case Keys.Escape:
                    Close();
                    break;
            }
        }

        private void Form_ThemHopDong_FormClosing(object sender, FormClosingEventArgs e)
        {
            Form_Template.intIDMaKH = 0;
            Form_Template.Edit = false;
        }
    }
}