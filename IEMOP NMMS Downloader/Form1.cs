using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;
using Newtonsoft.Json;

namespace IEMOP_NMMS_Downloader
{
    public partial class Form1 : Form
    {
        DataTable dtRD = new DataTable();
        DataTable dtURL = new DataTable();
        DataTable dtSettings = new DataTable();
        string ResourceDBPath = Application.StartupPath + @"\DB\ResourcesDetails.csv";
        string URLDBPath = Application.StartupPath + @"\DB\URL.csv";
        string EntryStatus = "";

        string operation = "exportResults";
        string exportResultsConf = Application.StartupPath + @"\ExportResultsConf.xml";
        string regionName = "";
        string commodity = "";

        string result = "";
        string downloadTimeLog = "";
        string url = "";
        bool isPrimary = true;
        bool isBess = false;

        private Task _rtdTask;
        private Task _rtdResTask;
        private Task _dapTask;
        private Task _hapTask;
        private Task _dcsTask;
        private Task _rtd5Task;
        private Task _rtd5ResTask;

        private string API_ENDPOINT = "https://122.54.73.61:441/api/logs";
        private string BEARER_TOKEN = "oGf1apQoRfQiMqhpvjV2HG0Og8pGgJGarfk2AdWWjpMrtzPcof15zEoqb4RPjgi4";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            getSettings();
            //CreateDTResourceDetails();
            CreateDTURL();
            //CreateDTSettings();
            LoadURL();
            url = dtURL.Rows[0]["Primary"].ToString();
            isPrimary = true;
            lblUrl.Text = url;
            //LoadDTResourceDetails();
            //LoadDTSettings();
            //ResourceControls(true);

            System.Threading.Thread.Sleep(3000);
            btnStart_Click(sender, e);
        }

        void getSettings()
        {
            txtPlantName.Text = Properties.Settings.Default.SiteName;
            txtUnits.Text = Properties.Settings.Default.Units;
            txtCertificate.Text = Properties.Settings.Default.Certificate;
            txtPassword.Text = Properties.Settings.Default.Password;
            txtRootFolder.Text = Properties.Settings.Default.Destination;
            isBess = Properties.Settings.Default.IsBESS;
        }

        #region Datatables
        private void CreateDTResourceDetails()
        {
            dtRD = new DataTable();
            dtRD.Columns.Add("ID", typeof(int));
            dtRD.Columns.Add("PlantName", typeof(string));
            dtRD.Columns.Add("Units", typeof(string));
            dtRD.Columns.Add("CertificateName", typeof(string));
            dtRD.Columns.Add("Password", typeof(string));
        }

        private void LoadDTResourceDetails()
        {
            dtRD.Clear();
            using (TextFieldParser csvParser = new TextFieldParser(ResourceDBPath))
            {
                csvParser.CommentTokens = new string[] { "#" };
                csvParser.SetDelimiters(new string[] { "," });
                csvParser.HasFieldsEnclosedInQuotes = true;

                // Skip the row with the column names
                csvParser.ReadLine();

                while (!csvParser.EndOfData)
                {
                    string[] fields = csvParser.ReadFields();
                    dtRD.Rows.Add(Convert.ToInt32(fields[0]), fields[1], fields[2], fields[3], fields[4]);
                }
            }

            dtResourceDetails.DataSource = dtRD;
            dtResourceDetails.Columns[4].Visible = false;
            dtResourceDetails.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }

        private void LoadURL()
        {
            dtURL.Clear();
            using (TextFieldParser csvParser = new TextFieldParser(URLDBPath))
            {
                csvParser.CommentTokens = new string[] { "#" };
                csvParser.SetDelimiters(new string[] { "," });
                csvParser.HasFieldsEnclosedInQuotes = true;

                // Skip the row with the column names
                csvParser.ReadLine();

                while (!csvParser.EndOfData)
                {
                    string[] fields = csvParser.ReadFields();
                    dtURL.Rows.Add(fields[0], fields[1]);
                }
            }
        }
        private void CreateDTURL()
        {
            dtURL = new DataTable();
            dtURL.Columns.Add("Primary");
            dtURL.Columns.Add("Secondary");
        }

        private  void CreateDTSettings()
        {
            dtSettings = new DataTable();
            dtSettings.Columns.Add("WebURL");
            dtSettings.Columns.Add("SiteName");
            dtSettings.Columns.Add("Units");
            dtSettings.Columns.Add("CertificateURL");
            dtSettings.Columns.Add("Password");
        }

        private void LoadDTSettings()
        {
            dtSettings.Clear();
            for(int x=0; x<= dtRD.Rows.Count-1; x++)
            {
                dtSettings.Rows.Add(dtURL.Rows[0]["Primary"].ToString(),
                    dtRD.Rows[x]["PlantName"].ToString(),
                    dtRD.Rows[x]["Units"].ToString().Replace("|",","),
                    dtRD.Rows[x]["CertificateName"].ToString(),
                    dtRD.Rows[x]["Password"].ToString());
            }
        }
        private void AddRowDTResource()
        {
            int row = 0;
            if (dtRD.Rows.Count == 0)
            {
                row = 1;
            }
            else
            {
                row = Convert.ToInt32(dtRD.Rows[dtRD.Rows.Count - 1]["ID"].ToString()) + 1;
            }
            dtRD.Rows.Add(row, txtPlantName.Text, txtUnits.Text, txtCertificate.Text, txtPassword.Text,txtRootFolder.Text);
            dtRD.AcceptChanges();
            File.AppendAllText(ResourceDBPath, $"{row},{txtPlantName.Text},{txtUnits.Text},{txtCertificate.Text},{txtPassword.Text},{txtRootFolder.Text}" + Environment.NewLine);
        }

        private void UpdateDTResource()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ID,PlantName,Units,CertificateName,Password");

            dtRD.Rows[dtResourceDetails.CurrentRow.Index]["PlantName"] = txtPlantName.Text;
            dtRD.Rows[dtResourceDetails.CurrentRow.Index]["Units"] = txtUnits.Text;
            dtRD.Rows[dtResourceDetails.CurrentRow.Index]["CertificateName"] = txtCertificate.Text;
            dtRD.Rows[dtResourceDetails.CurrentRow.Index]["Password"] = txtPassword.Text;
            dtRD.Rows[dtResourceDetails.CurrentRow.Index]["RootFolder"] = txtRootFolder.Text;
            dtRD.AcceptChanges();

            for (int x = 0; x <= dtRD.Rows.Count - 1; x++)
            {
                sb.AppendLine($"{dtRD.Rows[x]["ID"].ToString()},{dtRD.Rows[x]["PlantName"].ToString()},{dtRD.Rows[x]["Units"].ToString()},{dtRD.Rows[x]["CertificateName"].ToString()},{dtRD.Rows[x]["Password"].ToString()},");
            }
            File.WriteAllText(ResourceDBPath, sb.ToString());
        }

        private void DeleteDTResource()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ID,PlantName,Units,CertificateName,Password");
            for (int x = 0; x <= dtRD.Rows.Count - 1; x++)
            {
                sb.AppendLine($"{dtRD.Rows[x]["ID"].ToString()},{dtRD.Rows[x]["PlantName"].ToString()},{dtRD.Rows[x]["PlantName"].ToString()},{dtRD.Rows[x]["Units"].ToString()},{dtRD.Rows[x]["CertificateName"].ToString()},{dtRD.Rows[x]["Password"].ToString()}");
            }
            File.WriteAllText(ResourceDBPath, sb.ToString());
        }
        #endregion

        #region Settings
        private void dtResourceDetails_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dtResourceDetails.Rows.Count >= 1)
            {
                txtPlantName.Text = dtResourceDetails[1, dtResourceDetails.CurrentRow.Index].Value.ToString();
                txtUnits.Text = dtResourceDetails[2, dtResourceDetails.CurrentRow.Index].Value.ToString();
                txtCertificate.Text = dtResourceDetails[3, dtResourceDetails.CurrentRow.Index].Value.ToString();
                txtPassword.Text = dtResourceDetails[4, dtResourceDetails.CurrentRow.Index].Value.ToString();
            }
        }
        private void chbConfig_CheckedChanged(object sender, EventArgs e)
        {
            if (chbConfig.Checked)
            {
                this.Height = 470;
            }
            else
            {
                this.Height = 132;
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dtResourceDetails.Rows.Count >= 1)
            {
                DialogResult dialogResult = MessageBox.Show("Are you sure you want to Delete?", "Delete Details", MessageBoxButtons.YesNo);
                if (dialogResult == DialogResult.Yes)
                {
                    dtRD.Rows[dtResourceDetails.CurrentRow.Index].Delete();
                    dtRD.AcceptChanges();
                    DeleteDTResource();
                    LoadDTSettings();
                }
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if(txtPlantName.Text == "")
            return;
            
            if (dtResourceDetails.Rows.Count >= 1)
            {
                EntryStatus = "Edit";
                ResourceControls(false);
                txtPlantName.Focus();
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            ResourceControls(true);
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (txtPlantName.Text == "")
            {
                MessageBox.Show("Invalid Plant Name!");
                return;
            }
            else if (txtUnits.Text == "")
            {
                MessageBox.Show("Invalid Resources/Units!");
                return;
            }
            else if (txtCertificate.Text == "")
            {
                MessageBox.Show("Invalid Certificate Name!");
                return;
            }
            else if (txtPassword.Text == "")
            {
                MessageBox.Show("Password must not empty!");
                return;
            }else if (txtRootFolder.Text == "")
            {
                MessageBox.Show("Root Folder must not empty!");
                return;
            }

            UpdateDTResource();
            //if (EntryStatus == "Add")
            //{
            //    AddRowDTResource();
            //    MessageBox.Show("Resource Details successfully added.");
            //}
            //else
            //{
                
            //    MessageBox.Show("Resource Details successfully updated.");
            //}
            LoadDTSettings();
            ResourceControls(true);
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            EntryStatus = "Add";
            ResourceControls(false);
            txtPlantName.Focus();
            ClearResourceText();
        }

        private void ResourceControls(bool flag)
        {
            txtUnits.ReadOnly = flag;
            txtPlantName.ReadOnly = flag;
            txtPassword.ReadOnly = flag;
            txtCertificate.ReadOnly = flag;

            btnAdd.Enabled = flag;
            btnCancel.Enabled = !flag;
            btnDelete.Enabled = flag;
            btnEdit.Enabled = flag;
            btnSave.Enabled = !flag;
            dtResourceDetails.Enabled = flag;
        }

        private void ClearResourceText()
        {
            txtUnits.Text = "";
            txtPlantName.Text = "";
            txtPassword.Text = "";
            txtCertificate.Text = "";
        }
        #endregion

        #region NMMS Downloading
        public async Task<(string msgResult, string lastUrl)> DownloadData(string resultType, string marketRun, DateTime downloadTime, string runTime, string intervalEnd, bool isManual)
        {
            result = "";
            downloadTimeLog = "";
            string msgResult = "";
            string PlantName = "";
            string certName = "";
            string password = "";
            string friendlyName = "";
            string priceNode = "";
            string commodity = "En,Ru,Rd,Fr,Dr";

            //url = dtURL.Rows[0]["Primary"].ToString();
            certName = Application.StartupPath + @"\Certificates\" + txtCertificate.Text;
            password = txtPassword.Text;
            friendlyName = "";

            priceNode = txtUnits.Text;
            PlantName = txtPlantName.Text;

            //msgResult = extract.return_textval(extract.extract_mpi(operation, url, certName, password, friendlyName, exportResultsConf, resultType, marketRun, "", runTime, "", priceNode, intervalEnd, PlantName, marketRun, txtRootFolder.Text));
            ////msgResult = $"units: {priceNode} | plant: {PlantName} |  url: {url} | certName: {certName} "; 
            //Logs(marketRun, PlantName, downloadTime, DateTime.Now, msgResult, false);

            //re-try 1 downloading if failed
            try
            {
                int retryCount = 3;
                for (int i = 0; i <= retryCount; i++)
                {
                    if (resultType.Contains("ReserveSchedule"))
                    {
                        msgResult = extract.return_textval(extract.extract_mpi(operation, url, certName, password, friendlyName, exportResultsConf, resultType, marketRun, "", runTime, commodity, priceNode, intervalEnd, PlantName, "Reserve " + marketRun, txtRootFolder.Text));
                    }
                    else
                    {
                        msgResult = extract.return_textval(extract.extract_mpi(operation, url, certName, password, friendlyName, exportResultsConf, resultType, marketRun, "", runTime, "", priceNode, intervalEnd, PlantName, marketRun, txtRootFolder.Text));
                    }
                    //msgResult = $"units: {priceNode} | plant: {PlantName} |  url: {url} | certName: {certName} "; 
                    Logs(marketRun, PlantName, downloadTime, DateTime.Now, msgResult, false);

                    if (msgResult == "SUCCESS")
                    {
                        await WriteLogToApi("Successfully Downloaded", url, "", txtPlantName.Text, "RTD", "success");
                        break; // Exit loop if download succeeds
                    }
                        

                    isPrimary = !isPrimary;
                    url = dtURL.Rows[0][isPrimary ? "Primary" : "Secondary"].ToString();
                    await Task.Delay(3000);
                }
                if (msgResult != "SUCCESS")
                {
                   await WriteLogToApi("Download failed.", url, msgResult, txtPlantName.Text, "RTD", "failed");
                }
                    
            }
            catch(Exception ex)
            {
                msgResult = ex.Message;
                await WriteLogToApi ("Download failed.", url, msgResult, txtPlantName.Text, "RTD", "failed");
                Logs(marketRun, PlantName, downloadTime, DateTime.Now, msgResult, false);
            }

            return (msgResult,url);
        }

        private async void timer1_Tick(object sender, EventArgs e)
        {
            DateTime downloadTime = DateTime.Now;
            
            if (DateTime.Now.Second == 0)
            {
                //Clear Listbox
                if (downloadTime.Minute == 0)
                {
                    listBox1.Items.Clear();
                }
                // Download RTD Data
                if (downloadTime.Minute % 5 == 3)
                {
                    DateTime dt = DateTime.Now;

                    if (_rtdTask == null || _rtdTask.IsCompleted)
                    {
                        _rtdTask = DownloadAndUpdate("RTDSchedules", "RTD", dt, dt.AddMinutes(2).ToString("MM/dd/yyyy HH:mm:00"), "RTD Download");
                    }

                    if (isBess && (_rtdResTask == null || _rtdResTask.IsCompleted))
                    {
                        _rtdResTask = DownloadAndUpdate("RTDReserveSchedule", "RTD", dt, dt.AddMinutes(2).ToString("MM/dd/yyyy HH:mm:00"), "RTD Reserve Download");
                    }
                }

                // Download DAP Data
                //if (downloadTime.Minute == 20)
                //{
                //    if (_dapTask == null || _dapTask.IsCompleted)
                //    {
                //        _dapTask = Task.Run(() =>
                //        {
                //            DateTime dt = DateTime.Now;
                //            var res = DownloadData("MPSchedules", "DAP", dt, dt.ToString("MM/dd/yyyy HH:00:00"), "", false);
                //            UpdateListBox("DAP Download", res);
                //        });
                //    }
                //}


                // Download HAP Data
                //if (downloadTime.Minute % 5 == 0)
                //{
                //    if (_hapTask == null || _hapTask.IsCompleted)
                //    {
                //        _hapTask = Task.Run(() =>
                //        {
                //            DateTime dt = DateTime.Now;
                //            var res = DownloadData("MPSchedules", "HAP", dt, dt.ToString("MM/dd/yyyy HH:mm:00"), "", false);
                //            UpdateListBox("HAP Download", res);
                //        });
                //    }
                //}


                // Download DCS Data
                //if (downloadTime.Minute % 5 == 4)
                //{
                //    if (_dcsTask == null || _dcsTask.IsCompleted)
                //    {
                //        _dcsTask = Task.Run(() =>
                //        {
                //            DateTime dt = DateTime.Now;
                //            var res = DownloadData("DCSResourceCompliance", "DTC", dt, "", dt.AddMinutes(-4).ToString("MM/dd/yyyy HH:mm:00"), false);
                //            UpdateListBox("DCS Download", res);
                //        });
                //    }
                //}
            }
            if (DateTime.Now.Second == 5)
            {
                
                if (downloadTime.Minute % 5 == 0)
                {
                    DateTime dt = DateTime.Now;
                    // Download RTD Data (Every 5 minutes)
                    if (_rtdTask == null || _rtdTask.IsCompleted)
                    {
                        _rtdTask = DownloadAndUpdate("RTDSchedules", "RTD", dt, dt.AddMinutes(2).ToString("MM/dd/yyyy HH:mm:00"), "RTD Download");
                    }

                    if (isBess && (_rtdResTask == null || _rtdResTask.IsCompleted))
                    {
                        _rtdResTask = DownloadAndUpdate("RTDReserveSchedule", "RTD", dt, dt.AddMinutes(2).ToString("MM/dd/yyyy HH:mm:00"), "RTD Reserve Download");
                    }
                }
                        

                    // Download DCS Data (Every 5 minutes)
                    //if (_dcsTask == null || _dcsTask.IsCompleted)
                    //{
                    //    _dcsTask = Task.Run(() =>
                    //    {
                    //        DateTime dt = DateTime.Now;
                    //        var res = DownloadData("DCSResourceCompliance", "DTC", dt, "", dt.AddMinutes(-5).ToString("MM/dd/yyyy HH:mm:00"), false);
                    //        UpdateListBox("DCS Download", res);
                    //    });
                    //}
            }
        }

        private async Task DownloadAndUpdate(string resultType, string marketRun, DateTime dt, string intervalEnd, string prefix)
        {
            try
            {
                var (res, lastUrl) = await DownloadData(resultType, marketRun, dt, "", intervalEnd, false);
                UpdateListBox(prefix, res);
                UpdateLabel(lblUrl, lastUrl);
            }
            catch (Exception ex)
            {
                UpdateListBox($"{prefix} Error", ex.Message);
            }
        }

        private void UpdateLabel(Label label, string text)
        {
            if (label.InvokeRequired)
                label.Invoke(new Action(() => label.Text = text));
            else
                label.Text = text;
        }

        private void Logs(string Type, string PlantName, DateTime StartTime, DateTime EndTime, string Result, bool isManual)
        {
            try
            {
                string stat = "";
                if (isManual)
                {
                    stat = "| Manual Download";
                }
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"Data:{Type} | PlantName:{PlantName} | Result:{Result} | DownloadTime:{StartTime}-{EndTime} {stat}");
                File.AppendAllText(Application.StartupPath + $@"\Logs\{DateTime.Now.ToString("yyyyMMdd")}.csv", sb.ToString());
            }
            catch{}
            
        }
        #endregion

        private void btnStart_Click(object sender, EventArgs e)
        {
            //MessageBox.Show(url);
            if (txtPlantName.Text == "")
            {
                MessageBox.Show("Please input Plant Name.");
                return;
            }else if (txtCertificate.Text == "")
            {
                MessageBox.Show("Please input Cert Name.");
                return;
            }
            else if (txtPassword.Text == "")
            {
                MessageBox.Show("Please input Password.");
                return;
            }
            else if (txtUnits.Text == "")
            {
                MessageBox.Show("Please input Units");
                return;
            }
            else if (txtRootFolder.Text == "")
            {
                MessageBox.Show("Please input Download Root Folder");
                return;
            }


            if (btnStart.Text == "Start Download")
            {
                btnStart.Text = "Stop Download";
                timer1.Enabled = true;
                lblDownloadStatus.Text = "Downloading...";
                txtCertificate.Enabled = false;
                txtPassword.Enabled = false;
                txtPlantName.Enabled = false;
                txtRootFolder.Enabled = false;
                txtUnits.Enabled = false;
            }
            else
            {
                btnStart.Text = "Start Download";
                timer1.Enabled = false;
                lblDownloadStatus.Text = "Download has stopped..";

                txtCertificate.Enabled = true;
                txtPassword.Enabled = true;
                txtPlantName.Enabled = true;
                txtRootFolder.Enabled = true;
                txtUnits.Enabled = true;
            }
        }

        private void btnManualDownload_Click(object sender, EventArgs e)
        {
            if(cbType.Text == "")
            {
                MessageBox.Show("No selected data type!");
                return;
            }
            DateTime downloadTime = DateTime.Now;
            //if (cbType.Text == "HAP")
            //{
            //    DownloadData("MPSchedules", "HAP", downloadTime, dtpDateTime.Text + ":00", "", true);
            //}
            //else if(cbType.Text == "DEMAND")
            //{
            //}
            //else if(cbType.Text == "DTC")
            //{
            //    DownloadData("DCSResourceCompliance", "DTC", downloadTime, "", dtpDateTime.Text + ":00", true);
            //}
            if (cbType.Text == "RTD")
            {
                DownloadData("RTDSchedules", "RTD", downloadTime, "", dtpDateTime.Text + ":00", true);
            }
            //else if (cbType.Text == "DAP")
            //{
            //    DownloadData("MPSchedules", "DAP", downloadTime, dtpDateTime.Text + ":00", "", true);
            //}
            //else if (cbType.Text == "DAPDEMAND")
            //{
            //}
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (FormWindowState.Minimized == this.WindowState)
            {
                this.Hide();
                notifyIcon1.Visible = true;
                notifyIcon1.BalloonTipText = lblDownloadStatus.Text;
                notifyIcon1.BalloonTipTitle = "IEMOP NMMS Data Downloader";
                notifyIcon1.BalloonTipIcon = ToolTipIcon.Info;
                notifyIcon1.ShowBalloonTip(500);
            }

            else if (FormWindowState.Normal == this.WindowState)
            {
                notifyIcon1.Visible = false;
            }
        }

        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            notifyIcon1.Visible = false;
        }

        private void txtRootFolder_TextChanged(object sender, EventArgs e)
        {

        }

        private void UpdateListBox(string message, string res)
        {
            DateTime dt = DateTime.Now;
            if (listBox1.InvokeRequired)
            {
                listBox1.Invoke(new Action(() => UpdateListBox(message, res)));
            }
            else
            {
                listBox1.Items.Add(message);
                listBox1.Items.Add($"Result: {res}");
                listBox1.Items.Add($"Time Finished: {dt:MM-dd-yyyy HH:mm:ss}");
                listBox1.SelectedIndex = listBox1.Items.Count - 1;
                listBox1.TopIndex = listBox1.Items.Count - 1;
            }
        }

        public async Task WriteLogToApi(string message, string url, string errorMessage, string unitNumber, string marketRun, string status)
        {
            // Ensure TLS 1.2 (important on older .NET Framework builds)
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

            // DEV ONLY: accept self-signed certs (temporary). Remove or guard this in production!
            RemoteCertificateValidationCallback originalCallback = ServicePointManager.ServerCertificateValidationCallback;
            ServicePointManager.ServerCertificateValidationCallback = (sender, cert, chain, sslPolicyErrors) => true;

            var date = DateTime.Now;
            string timestamp = date.ToString("HH:mm:ss");

            var payload = new
            {
                url = url,
                message = message,
                errorMessage = errorMessage,
                unitNumber = unitNumber,
                marketRun = marketRun,
                status = status,
                downloader = "API"
            };

            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", BEARER_TOKEN);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    string json = JsonConvert.SerializeObject(payload);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await client.PostAsync(API_ENDPOINT, content);

                    if (response.IsSuccessStatusCode)
                    {
                        Console.WriteLine($"[API LOG] {timestamp} - Unit:{payload.unitNumber}|Run:{payload.marketRun}|Status:{payload.status}|URL:{payload.url}|Message:{payload.message}");
                    }
                    else
                    {
                        Console.WriteLine($"⚠ Failed to send log to API. StatusCode: {response.StatusCode}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("⚠ Failed to send log to API: " + ex.Message);
            }
        }
    }
}
