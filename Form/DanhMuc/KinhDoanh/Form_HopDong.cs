using DevExpress.XtraEditors;
using ExcelDataReader;
using QuanLyBanHang.Class;
using SimpleBroker;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Forms;
using VisualStudio2019.Class;

namespace VisualStudio2019.Form
{
    public partial class Form_HopDong : XtraForm
    {
        //private const string HopDongTemplatePath = @"C:\Users\SVG0110\Desktop\Data\HopDongMau.doc";
        private static readonly string HopDongTemplatePath = System.Windows.Forms.Application.StartupPath + @"\config\HopDongMau.doc";

        public Form_HopDong()
        {
            InitializeComponent();
            richEditControl1.Visible = false;
            gvKhachHang.CustomDrawRowIndicator += (ss, ee) => { GridViewHelper.GridView_CustomDrawRowIndicator(ss, ee, grcKhachHang, gvKhachHang); };
            GetPhanQuyen();
        }

        public void GetPhanQuyen()
        {
            var data = ExecSQL.ExecProcedureDataFistOrDefault<QuyenHan>("sp_PhanQuyenSelectById", new
            {
                NhomQuyen = Form_Template.QuyenHan,
                Menu = 10
            });
            if (data == null) { return; }
            BtnThem.Enabled = data.Luu;           
            BtnXoa.Enabled = data.Xoa;
            BtnSua.Enabled = data.Sua;
            btnOptionExcel.Enabled = data.Excel;
            BtnIn.Enabled = data.InAn;
        }

        private void OnNext(MessageBroker value)
        {
            if (value.task == "them_hopdong")
            {
                GetHopDong();
            }
        }

        private void Form_Khachhang_Load(object sender, EventArgs e)
        {
            this.Subscribe<MessageBroker>(OnNext);
            GetHopDong();
        }

        public async void GetHopDong()
        {
            var y = gvKhachHang.FocusedRowHandle;
            var x = gvKhachHang.TopRowIndex;
            var lstKhachHang = await ExecSQL.ExecProcedureDataAsyncAsDataTable("spGetHopDong");
            grcKhachHang.DataSource = lstKhachHang;
            lblMaKH.DataBindings.Clear();
            lblMaKH.DataBindings.Add("text", lstKhachHang, "ID");
          
            gvKhachHang.FocusedRowHandle = y;
            gvKhachHang.TopRowIndex = x;
        }

        private void BtnDong_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            Close();
        }

        private void BtnNap_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            GetHopDong();
        }

        private void BtnThem_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            Form_Template.Edit = false;
            Form_ThemHopDong frm = new Form_ThemHopDong();
            frm.ShowDialog();
        }

        private void BtnSua_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            Form_Template.Edit = true;
            Form_Template.intIDMaKH = Convert.ToInt32(lblMaKH.Text);
            Form_ThemKhachhang frm = new Form_ThemKhachhang();
            frm.ShowDialog();
        }

        private void BtnXoa_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            var i = gvKhachHang.FocusedRowHandle;
            var dgr = XtraMessageBox.Show("Có muốn xóa tên khách hàng (" + gvKhachHang.GetRowCellValue(i,"TenKhachHang") + ") này không?", "Xác Nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dgr != DialogResult.Yes) { return; }
            var data = ExecSQL.ExecProcedureSacalar("sp_KhachHangDeleteByID", new
            {
                ID = Convert.ToInt32(lblMaKH.Text)
            });
            if (data.ToString() == "1")
            {
                GetHopDong();
                XtraMessageBox.Show("Xóa khách hàng thành công", "Thông Báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                XtraMessageBox.Show("Xóa khách hàng không thành công", "Cảnh Báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnExcel_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            if (gvKhachHang.SelectedRowsCount <= 0)
            {
                XtraMessageBox.Show("Không có dữ liệu để xuất.", "Cảnh Báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            xtraSaveFileDialog1.Filter = "Excel files |*.xlsx";
            xtraSaveFileDialog1.FileName = "DanhSachKhachHang_" + DateTime.Now.ToString("dd-MM-yyyy HH-mm-ss");
            if (xtraSaveFileDialog1.ShowDialog() != DialogResult.OK) { return; }
            grcKhachHang.ExportToXlsx(xtraSaveFileDialog1.FileName);         
            Process.Start(new ProcessStartInfo(xtraSaveFileDialog1.FileName) { UseShellExecute = true });

        }

        private async void BtnIn_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            var selectedRows = gvKhachHang.GetSelectedRows()
                .Where(rowHandle => rowHandle >= 0)
                .ToArray();
            if (selectedRows.Length == 0)
            {
                XtraMessageBox.Show("Vui lòng chọn ít nhất một hợp đồng để xuất file.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var firstSelectedDataRow = selectedRows
                .Select(gvKhachHang.GetDataRow)
                .FirstOrDefault(row => row != null);
            DataColumn gridIdColumn = null;
            if (firstSelectedDataRow != null)
            {
                gridIdColumn = firstSelectedDataRow.Table.Columns.Cast<DataColumn>()
                    .FirstOrDefault(column => string.Equals(column.ColumnName, "ID", StringComparison.OrdinalIgnoreCase));
            }
            if (gridIdColumn == null)
            {
                XtraMessageBox.Show("Không lấy được mã ID của hợp đồng đã chọn.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rowHandle in selectedRows)
            {
                var selectedDataRow = gvKhachHang.GetDataRow(rowHandle);
                if (selectedDataRow == null)
                {
                    continue;
                }

                var id = Convert.ToString(selectedDataRow[gridIdColumn.ColumnName]);
                if (!string.IsNullOrWhiteSpace(id))
                {
                    selectedIds.Add(id);
                }
            }
            if (selectedIds.Count == 0)
            {
                XtraMessageBox.Show("Không lấy được mã ID của hợp đồng đã chọn.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!File.Exists(HopDongTemplatePath))
            {
                XtraMessageBox.Show("Không tìm thấy file mẫu hợp đồng:\r\n" + HopDongTemplatePath, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var lstKhachHang = await ExecSQL.ExecProcedureDataAsyncAsDataTable("spGetHopDong");
                if (lstKhachHang == null || lstKhachHang.Rows.Count == 0)
                {
                    XtraMessageBox.Show("Không tồn tại dữ liệu hợp đồng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var idColumn = lstKhachHang.Columns.Cast<DataColumn>()
                    .FirstOrDefault(column => string.Equals(column.ColumnName, "ID", StringComparison.OrdinalIgnoreCase));
                if (idColumn == null)
                {
                    XtraMessageBox.Show("Dữ liệu từ spGetHopDong không có cột ID.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var selectedContracts = lstKhachHang.Clone();
                foreach (DataRow contract in lstKhachHang.Rows)
                {
                    if (selectedIds.Contains(Convert.ToString(contract[idColumn])))
                    {
                        selectedContracts.ImportRow(contract);
                    }
                }

                if (selectedContracts.Rows.Count == 0)
                {
                    XtraMessageBox.Show("Không tìm thấy dữ liệu cho hợp đồng đã chọn.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                xtraSaveFileDialog1.Filter = "Word Document (*.docx)|*.docx";
                xtraSaveFileDialog1.FileName = "HopDong_" + DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") + ".docx";
                if (xtraSaveFileDialog1.ShowDialog() != DialogResult.OK)
                {
                    return;
                }

                var selectedOutputPath = xtraSaveFileDialog1.FileName;
                if (!string.Equals(Path.GetExtension(selectedOutputPath), ".docx", StringComparison.OrdinalIgnoreCase))
                {
                    selectedOutputPath += ".docx";
                }

                var outputDirectory = Path.GetDirectoryName(selectedOutputPath) ?? Environment.CurrentDirectory;
                var outputBaseName = Path.GetFileNameWithoutExtension(selectedOutputPath);
                var selectedIdColumn = selectedContracts.Columns[idColumn.ColumnName];
                var contractNumberColumn = selectedContracts.Columns.Cast<DataColumn>()
                    .FirstOrDefault(column => string.Equals(column.ColumnName, "ContractNo", StringComparison.OrdinalIgnoreCase));
                var invalidFileNameChars = Path.GetInvalidFileNameChars();

                for (var index = 0; index < selectedContracts.Rows.Count; index++)
                {
                    var contract = selectedContracts.Rows[index];
                    var contractOutputPath = selectedOutputPath;
                    if (selectedContracts.Rows.Count > 1)
                    {
                        var suffix = contractNumberColumn == null
                            ? Convert.ToString(contract[selectedIdColumn])
                            : Convert.ToString(contract[contractNumberColumn]);
                        var safeSuffix = string.Join("_", suffix.Split(invalidFileNameChars, StringSplitOptions.RemoveEmptyEntries));
                        if (string.IsNullOrWhiteSpace(safeSuffix))
                        {
                            safeSuffix = Convert.ToString(contract[selectedIdColumn]);
                        }

                        contractOutputPath = Path.Combine(
                            outputDirectory,
                            outputBaseName + "_" + (index + 1) + "_" + safeSuffix + ".docx");
                    }

                    var singleContract = selectedContracts.Clone();
                    singleContract.ImportRow(contract);
                    richEditControl1.LoadDocument(HopDongTemplatePath, DevExpress.XtraRichEdit.DocumentFormat.OpenXml);
                    var mergeOptions = richEditControl1.Document.CreateMailMergeOptions();
                    mergeOptions.DataSource = singleContract;
                    mergeOptions.MergeMode = DevExpress.XtraRichEdit.API.Native.MergeMode.NewSection;
                    richEditControl1.Document.MailMerge(
                        mergeOptions,
                        contractOutputPath,
                        DevExpress.XtraRichEdit.DocumentFormat.OpenXml);

                    Process.Start(new ProcessStartInfo(contractOutputPath) { UseShellExecute = true });
                }

                XtraMessageBox.Show("Xuất thành công " + selectedContracts.Rows.Count + " hợp đồng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show("Không thể xuất hợp đồng.\r\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void grcKhachHang_DoubleClick(object sender, EventArgs e)
        {
            Form_Template.Edit = true;
            Form_Template.intIDMaKH = Convert.ToInt32(lblMaKH.Text);
            Form_ThemKhachhang frm = new Form_ThemKhachhang();
            frm.ShowDialog();
        }

    
    }
}
