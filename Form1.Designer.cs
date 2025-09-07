namespace Rgsapp
{
    partial class Form1
    {
        /// <summary>
        /// 必要なデザイナー変数です。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 使用中のリソースをすべてクリーンアップします。
        /// </summary>
        /// <param name="disposing">マネージド リソースを破棄する場合は true を指定し、その他の場合は false を指定します。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows フォーム デザイナーで生成されたコード

        /// <summary>
        /// デザイナー サポートに必要なメソッドです。このメソッドの内容を
        /// コード エディターで変更しないでください。
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            this.btnRaDay = new System.Windows.Forms.Button();
            this.btnDbTest = new System.Windows.Forms.Button();
            this.btnCreateSchema = new System.Windows.Forms.Button();
            this.btnInitApp = new System.Windows.Forms.Button();
            this.btnMakeRaceHdr = new System.Windows.Forms.Button();
            this.btnSaveRA = new System.Windows.Forms.Button();
            this.btnSaveRAAll = new System.Windows.Forms.Button();
            this.btnCountRaRaw = new System.Windows.Forms.Button();
            this.btnDiagnose = new System.Windows.Forms.Button();
            this.btnUpsertRace = new System.Windows.Forms.Button();
            this.btnCheckUI = new System.Windows.Forms.Button();
            this.btnJVInit = new System.Windows.Forms.Button();
            this.btnCreatePhaseB = new System.Windows.Forms.Button();
            this.btnSaveResult = new System.Windows.Forms.Button();
            this.btnSaveOdds = new System.Windows.Forms.Button();
            this.btnOneClickDay = new System.Windows.Forms.Button();
            this.btnDiagInternal = new System.Windows.Forms.Button();
            this.btnOpenLog = new System.Windows.Forms.Button();
            this.btnRunDaily = new System.Windows.Forms.Button();
            this.btnRefreshOddsResults = new System.Windows.Forms.Button();
            this.btnOpenDayList = new System.Windows.Forms.Button();
            this.btnBuildRecent = new System.Windows.Forms.Button();
            this.btnOddsSnap = new System.Windows.Forms.Button();
            this.btnSaveScores = new System.Windows.Forms.Button();
            this.nudAlpha = new System.Windows.Forms.NumericUpDown();
            this.btnMakeMarks = new System.Windows.Forms.Button();
            this.dgvMarks = new System.Windows.Forms.DataGridView();
            this.btnOddsInit = new System.Windows.Forms.Button();
            this.btnScoresDummy = new System.Windows.Forms.Button();
            this.btnOddsSnapStart = new System.Windows.Forms.Button();
            this.btnOddsSnapStop = new System.Windows.Forms.Button();
            this.numOddsSnapSec = new System.Windows.Forms.NumericUpDown();
            this.btnOddsSnapDiag = new System.Windows.Forms.Button();
            this.btnBuildEntryMap = new System.Windows.Forms.Button();
            this.btnCheckJRDB = new System.Windows.Forms.Button();
            this.btnLoadFactorPack = new System.Windows.Forms.Button();
            this.btnCalcRGS = new System.Windows.Forms.Button();
            this.btnCalcAAS = new System.Windows.Forms.Button();
            this.lblAlphaVal = new System.Windows.Forms.Label();
            this.trackBarAlpha = new System.Windows.Forms.TrackBar();
            this.btnSelectPackVer = new System.Windows.Forms.Button();
            this.lblPackVer = new System.Windows.Forms.Label();
            this.cboPackVer = new System.Windows.Forms.ComboBox();
            this.btnLicenseToggle = new System.Windows.Forms.Button();
            this.btnExportCsvDay = new System.Windows.Forms.Button();
            this.btnExportCsvMeet = new System.Windows.Forms.Button();
            this.btnPremium = new System.Windows.Forms.Button();
            this.btnDiagnostics2 = new System.Windows.Forms.Button();
            this.btnExportSupportZip = new System.Windows.Forms.Button();
            this.btnFixKv = new System.Windows.Forms.Button();
            this.btnBrowseJrdbPath = new System.Windows.Forms.Button();
            this.btnAttachJrdbTest = new System.Windows.Forms.Button();
            this.btnMakeJrdbSqlite = new System.Windows.Forms.Button();
            this.btnOpenFactorDesigner = new System.Windows.Forms.Button();
            this.cboFactor = new System.Windows.Forms.ComboBox();
            this.btnRunFactor = new System.Windows.Forms.Button();
            this.btnAssembleScores = new System.Windows.Forms.Button();
            this.btnUseProVer = new System.Windows.Forms.Button();
            this.dgvFactorMix = new System.Windows.Forms.DataGridView();
            this.FactorCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.UseRgs = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.WeightRgs = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.UseAas = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.WeightAas = new System.Windows.Forms.DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)(this.nudAlpha)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMarks)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numOddsSnapSec)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBarAlpha)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFactorMix)).BeginInit();
            this.SuspendLayout();
            // 
            // btnRaDay
            // 
            this.btnRaDay.Location = new System.Drawing.Point(12, 341);
            this.btnRaDay.Name = "btnRaDay";
            this.btnRaDay.Size = new System.Drawing.Size(75, 23);
            this.btnRaDay.TabIndex = 0;
            this.btnRaDay.Text = "ra_day抽出";
            this.btnRaDay.UseVisualStyleBackColor = true;
            this.btnRaDay.Click += new System.EventHandler(this.btnTest_Click);
            // 
            // btnDbTest
            // 
            this.btnDbTest.Location = new System.Drawing.Point(12, 225);
            this.btnDbTest.Name = "btnDbTest";
            this.btnDbTest.Size = new System.Drawing.Size(75, 23);
            this.btnDbTest.TabIndex = 1;
            this.btnDbTest.Text = "DBテスト";
            this.btnDbTest.UseVisualStyleBackColor = true;
            this.btnDbTest.Click += new System.EventHandler(this.button2_Click_1);
            // 
            // btnCreateSchema
            // 
            this.btnCreateSchema.Location = new System.Drawing.Point(12, 485);
            this.btnCreateSchema.Name = "btnCreateSchema";
            this.btnCreateSchema.Size = new System.Drawing.Size(75, 23);
            this.btnCreateSchema.TabIndex = 2;
            this.btnCreateSchema.Text = "スキーマ作成";
            this.btnCreateSchema.UseVisualStyleBackColor = true;
            this.btnCreateSchema.Click += new System.EventHandler(this.btnCreateSchema_Click);
            // 
            // btnInitApp
            // 
            this.btnInitApp.Location = new System.Drawing.Point(12, 196);
            this.btnInitApp.Name = "btnInitApp";
            this.btnInitApp.Size = new System.Drawing.Size(75, 23);
            this.btnInitApp.TabIndex = 3;
            this.btnInitApp.Text = "設定初期化";
            this.btnInitApp.UseVisualStyleBackColor = true;
            this.btnInitApp.Click += new System.EventHandler(this.btnInitApp_Click);
            // 
            // btnMakeRaceHdr
            // 
            this.btnMakeRaceHdr.Location = new System.Drawing.Point(12, 370);
            this.btnMakeRaceHdr.Name = "btnMakeRaceHdr";
            this.btnMakeRaceHdr.Size = new System.Drawing.Size(139, 23);
            this.btnMakeRaceHdr.TabIndex = 4;
            this.btnMakeRaceHdr.Text = "RACE件数（ヘッダ生成）";
            this.btnMakeRaceHdr.UseVisualStyleBackColor = true;
            this.btnMakeRaceHdr.Click += new System.EventHandler(this.btnMakeRaceHdr_Click);
            // 
            // btnSaveRA
            // 
            this.btnSaveRA.Location = new System.Drawing.Point(12, 312);
            this.btnSaveRA.Name = "btnSaveRA";
            this.btnSaveRA.Size = new System.Drawing.Size(98, 23);
            this.btnSaveRA.TabIndex = 5;
            this.btnSaveRA.Text = "RA保存（当日）";
            this.btnSaveRA.UseVisualStyleBackColor = true;
            this.btnSaveRA.Click += new System.EventHandler(this.btnSaveRA_Click);
            // 
            // btnSaveRAAll
            // 
            this.btnSaveRAAll.Location = new System.Drawing.Point(12, 283);
            this.btnSaveRAAll.Name = "btnSaveRAAll";
            this.btnSaveRAAll.Size = new System.Drawing.Size(139, 23);
            this.btnSaveRAAll.TabIndex = 6;
            this.btnSaveRAAll.Text = "RA保存（検出日すべて）";
            this.btnSaveRAAll.UseVisualStyleBackColor = true;
            this.btnSaveRAAll.Click += new System.EventHandler(this.btnSaveRAAll_Click);
            // 
            // btnCountRaRaw
            // 
            this.btnCountRaRaw.Location = new System.Drawing.Point(12, 456);
            this.btnCountRaRaw.Name = "btnCountRaRaw";
            this.btnCountRaRaw.Size = new System.Drawing.Size(139, 23);
            this.btnCountRaRaw.TabIndex = 7;
            this.btnCountRaRaw.Text = "ra_raw件数（集計）";
            this.btnCountRaRaw.UseVisualStyleBackColor = true;
            this.btnCountRaRaw.Click += new System.EventHandler(this.btnCountRaRaw_Click);
            // 
            // btnDiagnose
            // 
            this.btnDiagnose.Location = new System.Drawing.Point(12, 427);
            this.btnDiagnose.Name = "btnDiagnose";
            this.btnDiagnose.Size = new System.Drawing.Size(98, 23);
            this.btnDiagnose.TabIndex = 8;
            this.btnDiagnose.Text = "診断(対象日)";
            this.btnDiagnose.UseVisualStyleBackColor = true;
            this.btnDiagnose.Click += new System.EventHandler(this.btnDiagnose_Click);
            // 
            // btnUpsertRace
            // 
            this.btnUpsertRace.Location = new System.Drawing.Point(12, 399);
            this.btnUpsertRace.Name = "btnUpsertRace";
            this.btnUpsertRace.Size = new System.Drawing.Size(75, 23);
            this.btnUpsertRace.TabIndex = 9;
            this.btnUpsertRace.Text = "RACE登録";
            this.btnUpsertRace.UseVisualStyleBackColor = true;
            this.btnUpsertRace.Click += new System.EventHandler(this.btnUpsertRace_Click);
            // 
            // btnCheckUI
            // 
            this.btnCheckUI.Location = new System.Drawing.Point(12, 514);
            this.btnCheckUI.Name = "btnCheckUI";
            this.btnCheckUI.Size = new System.Drawing.Size(117, 23);
            this.btnCheckUI.TabIndex = 10;
            this.btnCheckUI.Text = "UI診断（必須ボタン）";
            this.btnCheckUI.UseVisualStyleBackColor = true;
            this.btnCheckUI.Click += new System.EventHandler(this.btnCheckUI_Click);
            // 
            // btnJVInit
            // 
            this.btnJVInit.Location = new System.Drawing.Point(12, 254);
            this.btnJVInit.Name = "btnJVInit";
            this.btnJVInit.Size = new System.Drawing.Size(75, 23);
            this.btnJVInit.TabIndex = 11;
            this.btnJVInit.Text = "JVInit テスト";
            this.btnJVInit.UseVisualStyleBackColor = true;
            this.btnJVInit.Click += new System.EventHandler(this.button1_Click);
            // 
            // btnCreatePhaseB
            // 
            this.btnCreatePhaseB.Location = new System.Drawing.Point(12, 543);
            this.btnCreatePhaseB.Name = "btnCreatePhaseB";
            this.btnCreatePhaseB.Size = new System.Drawing.Size(75, 23);
            this.btnCreatePhaseB.TabIndex = 12;
            this.btnCreatePhaseB.Text = "RGS土台作成";
            this.btnCreatePhaseB.UseVisualStyleBackColor = true;
            this.btnCreatePhaseB.Click += new System.EventHandler(this.btnCreatePhaseB_Click);
            // 
            // btnSaveResult
            // 
            this.btnSaveResult.Location = new System.Drawing.Point(12, 623);
            this.btnSaveResult.Name = "btnSaveResult";
            this.btnSaveResult.Size = new System.Drawing.Size(98, 23);
            this.btnSaveResult.TabIndex = 13;
            this.btnSaveResult.Text = "結果保存(当日)";
            this.btnSaveResult.UseVisualStyleBackColor = true;
            this.btnSaveResult.Click += new System.EventHandler(this.btnSaveResult_Click);
            // 
            // btnSaveOdds
            // 
            this.btnSaveOdds.Location = new System.Drawing.Point(12, 652);
            this.btnSaveOdds.Name = "btnSaveOdds";
            this.btnSaveOdds.Size = new System.Drawing.Size(98, 23);
            this.btnSaveOdds.TabIndex = 14;
            this.btnSaveOdds.Text = "オッズ保存(直前)";
            this.btnSaveOdds.UseVisualStyleBackColor = true;
            this.btnSaveOdds.Click += new System.EventHandler(this.btnSaveOdds_Click);
            // 
            // btnOneClickDay
            // 
            this.btnOneClickDay.Location = new System.Drawing.Point(12, 681);
            this.btnOneClickDay.Name = "btnOneClickDay";
            this.btnOneClickDay.Size = new System.Drawing.Size(139, 23);
            this.btnOneClickDay.TabIndex = 15;
            this.btnOneClickDay.Text = "開催日→RACE一括";
            this.btnOneClickDay.UseVisualStyleBackColor = true;
            // 
            // btnDiagInternal
            // 
            this.btnDiagInternal.Location = new System.Drawing.Point(12, 114);
            this.btnDiagInternal.Name = "btnDiagInternal";
            this.btnDiagInternal.Size = new System.Drawing.Size(129, 34);
            this.btnDiagInternal.TabIndex = 16;
            this.btnDiagInternal.Text = "内蔵診断（SQL不要）";
            this.btnDiagInternal.UseVisualStyleBackColor = true;
            this.btnDiagInternal.Click += new System.EventHandler(this.btnDiagInternal_Click);
            // 
            // btnOpenLog
            // 
            this.btnOpenLog.Location = new System.Drawing.Point(12, 154);
            this.btnOpenLog.Name = "btnOpenLog";
            this.btnOpenLog.Size = new System.Drawing.Size(129, 36);
            this.btnOpenLog.TabIndex = 17;
            this.btnOpenLog.Text = "ログを開く";
            this.btnOpenLog.UseVisualStyleBackColor = true;
            this.btnOpenLog.Click += new System.EventHandler(this.btnOpenLog_Click);
            // 
            // btnRunDaily
            // 
            this.btnRunDaily.Location = new System.Drawing.Point(247, 196);
            this.btnRunDaily.Name = "btnRunDaily";
            this.btnRunDaily.Size = new System.Drawing.Size(98, 23);
            this.btnRunDaily.TabIndex = 18;
            this.btnRunDaily.Text = "ワンボタン実行";
            this.btnRunDaily.UseVisualStyleBackColor = true;
            this.btnRunDaily.Click += new System.EventHandler(this.btnRunDaily_Click);
            // 
            // btnRefreshOddsResults
            // 
            this.btnRefreshOddsResults.Location = new System.Drawing.Point(247, 225);
            this.btnRefreshOddsResults.Name = "btnRefreshOddsResults";
            this.btnRefreshOddsResults.Size = new System.Drawing.Size(110, 23);
            this.btnRefreshOddsResults.TabIndex = 19;
            this.btnRefreshOddsResults.Text = "結果/オッズ 更新";
            this.btnRefreshOddsResults.UseVisualStyleBackColor = true;
            this.btnRefreshOddsResults.Click += new System.EventHandler(this.btnRefreshOddsResults_Click);
            // 
            // btnOpenDayList
            // 
            this.btnOpenDayList.Location = new System.Drawing.Point(247, 254);
            this.btnOpenDayList.Name = "btnOpenDayList";
            this.btnOpenDayList.Size = new System.Drawing.Size(75, 23);
            this.btnOpenDayList.TabIndex = 20;
            this.btnOpenDayList.Text = "当日一覧";
            this.btnOpenDayList.UseVisualStyleBackColor = true;
            this.btnOpenDayList.Click += new System.EventHandler(this.btnOpenDayList_Click);
            // 
            // btnBuildRecent
            // 
            this.btnBuildRecent.Location = new System.Drawing.Point(247, 283);
            this.btnBuildRecent.Name = "btnBuildRecent";
            this.btnBuildRecent.Size = new System.Drawing.Size(143, 23);
            this.btnBuildRecent.TabIndex = 21;
            this.btnBuildRecent.Text = "最近N日→RACE一括";
            this.btnBuildRecent.UseVisualStyleBackColor = true;
            this.btnBuildRecent.Click += new System.EventHandler(this.btnBuildRecent_Click);
            // 
            // btnOddsSnap
            // 
            this.btnOddsSnap.Location = new System.Drawing.Point(12, 710);
            this.btnOddsSnap.Name = "btnOddsSnap";
            this.btnOddsSnap.Size = new System.Drawing.Size(110, 23);
            this.btnOddsSnap.TabIndex = 22;
            this.btnOddsSnap.Text = "オッズ(スナップ)";
            this.btnOddsSnap.UseVisualStyleBackColor = true;
            this.btnOddsSnap.Click += new System.EventHandler(this.btnOddsSnap_Click);
            // 
            // btnSaveScores
            // 
            this.btnSaveScores.Location = new System.Drawing.Point(12, 739);
            this.btnSaveScores.Name = "btnSaveScores";
            this.btnSaveScores.Size = new System.Drawing.Size(129, 23);
            this.btnSaveScores.TabIndex = 23;
            this.btnSaveScores.Text = "スコア更新(当日)";
            this.btnSaveScores.UseVisualStyleBackColor = true;
            this.btnSaveScores.Click += new System.EventHandler(this.btnSaveScores_Click);
            // 
            // nudAlpha
            // 
            this.nudAlpha.DecimalPlaces = 2;
            this.nudAlpha.Increment = new decimal(new int[] {
            5,
            0,
            0,
            131072});
            this.nudAlpha.Location = new System.Drawing.Point(284, 22);
            this.nudAlpha.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.nudAlpha.Name = "nudAlpha";
            this.nudAlpha.Size = new System.Drawing.Size(120, 19);
            this.nudAlpha.TabIndex = 24;
            this.nudAlpha.Value = new decimal(new int[] {
            60,
            0,
            0,
            131072});
            // 
            // btnMakeMarks
            // 
            this.btnMakeMarks.Location = new System.Drawing.Point(247, 350);
            this.btnMakeMarks.Name = "btnMakeMarks";
            this.btnMakeMarks.Size = new System.Drawing.Size(93, 23);
            this.btnMakeMarks.TabIndex = 25;
            this.btnMakeMarks.Text = "印作成(当日)";
            this.btnMakeMarks.UseVisualStyleBackColor = true;
            this.btnMakeMarks.Click += new System.EventHandler(this.btnMakeMarks_Click);
            // 
            // dgvMarks
            // 
            this.dgvMarks.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvMarks.Location = new System.Drawing.Point(742, 47);
            this.dgvMarks.Name = "dgvMarks";
            this.dgvMarks.RowTemplate.Height = 21;
            this.dgvMarks.Size = new System.Drawing.Size(718, 548);
            this.dgvMarks.TabIndex = 26;
            this.dgvMarks.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvMarks_CellContentClick);
            // 
            // btnOddsInit
            // 
            this.btnOddsInit.Location = new System.Drawing.Point(247, 312);
            this.btnOddsInit.Name = "btnOddsInit";
            this.btnOddsInit.Size = new System.Drawing.Size(98, 32);
            this.btnOddsInit.TabIndex = 27;
            this.btnOddsInit.Text = "オッズ器を作る";
            this.btnOddsInit.UseVisualStyleBackColor = true;
            this.btnOddsInit.Click += new System.EventHandler(this.btnOddsInit_Click);
            // 
            // btnScoresDummy
            // 
            this.btnScoresDummy.Location = new System.Drawing.Point(10, 768);
            this.btnScoresDummy.Name = "btnScoresDummy";
            this.btnScoresDummy.Size = new System.Drawing.Size(112, 36);
            this.btnScoresDummy.TabIndex = 28;
            this.btnScoresDummy.Text = "ダミースコア更新";
            this.btnScoresDummy.UseVisualStyleBackColor = true;
            this.btnScoresDummy.Click += new System.EventHandler(this.btnScoresDummy_Click);
            // 
            // btnOddsSnapStart
            // 
            this.btnOddsSnapStart.Location = new System.Drawing.Point(410, 47);
            this.btnOddsSnapStart.Name = "btnOddsSnapStart";
            this.btnOddsSnapStart.Size = new System.Drawing.Size(112, 42);
            this.btnOddsSnapStart.TabIndex = 29;
            this.btnOddsSnapStart.Text = "オッズスナップ開始";
            this.btnOddsSnapStart.UseVisualStyleBackColor = true;
            this.btnOddsSnapStart.Click += new System.EventHandler(this.btnOddsSnapStart_Click);
            // 
            // btnOddsSnapStop
            // 
            this.btnOddsSnapStop.Location = new System.Drawing.Point(410, 95);
            this.btnOddsSnapStop.Name = "btnOddsSnapStop";
            this.btnOddsSnapStop.Size = new System.Drawing.Size(112, 39);
            this.btnOddsSnapStop.TabIndex = 30;
            this.btnOddsSnapStop.Text = "停止";
            this.btnOddsSnapStop.UseVisualStyleBackColor = true;
            this.btnOddsSnapStop.Click += new System.EventHandler(this.btnOddsSnapStop_Click);
            // 
            // numOddsSnapSec
            // 
            this.numOddsSnapSec.Increment = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this.numOddsSnapSec.Location = new System.Drawing.Point(410, 22);
            this.numOddsSnapSec.Maximum = new decimal(new int[] {
            600,
            0,
            0,
            0});
            this.numOddsSnapSec.Minimum = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this.numOddsSnapSec.Name = "numOddsSnapSec";
            this.numOddsSnapSec.Size = new System.Drawing.Size(120, 19);
            this.numOddsSnapSec.TabIndex = 31;
            this.numOddsSnapSec.Value = new decimal(new int[] {
            30,
            0,
            0,
            0});
            // 
            // btnOddsSnapDiag
            // 
            this.btnOddsSnapDiag.Location = new System.Drawing.Point(410, 140);
            this.btnOddsSnapDiag.Name = "btnOddsSnapDiag";
            this.btnOddsSnapDiag.Size = new System.Drawing.Size(131, 37);
            this.btnOddsSnapDiag.TabIndex = 32;
            this.btnOddsSnapDiag.Text = "オッズスナップ集計(当日)";
            this.btnOddsSnapDiag.UseVisualStyleBackColor = true;
            this.btnOddsSnapDiag.Click += new System.EventHandler(this.btnOddsSnapDiag_Click);
            // 
            // btnBuildEntryMap
            // 
            this.btnBuildEntryMap.Location = new System.Drawing.Point(12, 572);
            this.btnBuildEntryMap.Name = "btnBuildEntryMap";
            this.btnBuildEntryMap.Size = new System.Drawing.Size(117, 45);
            this.btnBuildEntryMap.TabIndex = 33;
            this.btnBuildEntryMap.Text = "出走→馬IDひも付け";
            this.btnBuildEntryMap.UseVisualStyleBackColor = true;
            this.btnBuildEntryMap.Click += new System.EventHandler(this.btnBuildEntryMap_Click);
            // 
            // btnCheckJRDB
            // 
            this.btnCheckJRDB.Location = new System.Drawing.Point(166, 390);
            this.btnCheckJRDB.Name = "btnCheckJRDB";
            this.btnCheckJRDB.Size = new System.Drawing.Size(112, 40);
            this.btnCheckJRDB.TabIndex = 34;
            this.btnCheckJRDB.Text = "JRDBファイル確認";
            this.btnCheckJRDB.UseVisualStyleBackColor = true;
            this.btnCheckJRDB.Click += new System.EventHandler(this.btnCheckJRDB_Click);
            // 
            // btnLoadFactorPack
            // 
            this.btnLoadFactorPack.Location = new System.Drawing.Point(192, 456);
            this.btnLoadFactorPack.Name = "btnLoadFactorPack";
            this.btnLoadFactorPack.Size = new System.Drawing.Size(95, 23);
            this.btnLoadFactorPack.TabIndex = 35;
            this.btnLoadFactorPack.Text = "ファクター読込";
            this.btnLoadFactorPack.UseVisualStyleBackColor = true;
            this.btnLoadFactorPack.Click += new System.EventHandler(this.btnLoadFactorPack_Click);
            // 
            // btnCalcRGS
            // 
            this.btnCalcRGS.Location = new System.Drawing.Point(203, 514);
            this.btnCalcRGS.Name = "btnCalcRGS";
            this.btnCalcRGS.Size = new System.Drawing.Size(75, 23);
            this.btnCalcRGS.TabIndex = 0;
            this.btnCalcRGS.Text = "RGS計算";
            this.btnCalcRGS.Click += new System.EventHandler(this.btnCalcRGS_Click);
            // 
            // btnCalcAAS
            // 
            this.btnCalcAAS.Location = new System.Drawing.Point(203, 543);
            this.btnCalcAAS.Name = "btnCalcAAS";
            this.btnCalcAAS.Size = new System.Drawing.Size(75, 23);
            this.btnCalcAAS.TabIndex = 0;
            this.btnCalcAAS.Text = "AAS計算";
            this.btnCalcAAS.Click += new System.EventHandler(this.btnCalcAAS_Click);
            // 
            // lblAlphaVal
            // 
            this.lblAlphaVal.AutoSize = true;
            this.lblAlphaVal.Location = new System.Drawing.Point(671, 519);
            this.lblAlphaVal.Name = "lblAlphaVal";
            this.lblAlphaVal.Size = new System.Drawing.Size(43, 12);
            this.lblAlphaVal.TabIndex = 36;
            this.lblAlphaVal.Text = "α=0.60";
            // 
            // trackBarAlpha
            // 
            this.trackBarAlpha.Location = new System.Drawing.Point(480, 505);
            this.trackBarAlpha.Maximum = 100;
            this.trackBarAlpha.Name = "trackBarAlpha";
            this.trackBarAlpha.Size = new System.Drawing.Size(185, 45);
            this.trackBarAlpha.TabIndex = 37;
            this.trackBarAlpha.TickFrequency = 5;
            this.trackBarAlpha.Value = 60;
            this.trackBarAlpha.ValueChanged += new System.EventHandler(this.trackBarAlpha_ValueChanged);
            // 
            // btnSelectPackVer
            // 
            this.btnSelectPackVer.Location = new System.Drawing.Point(327, 399);
            this.btnSelectPackVer.Name = "btnSelectPackVer";
            this.btnSelectPackVer.Size = new System.Drawing.Size(75, 23);
            this.btnSelectPackVer.TabIndex = 38;
            this.btnSelectPackVer.Text = "ver切替";
            this.btnSelectPackVer.UseVisualStyleBackColor = true;
            this.btnSelectPackVer.Click += new System.EventHandler(this.btnSelectPackVer_Click);
            // 
            // lblPackVer
            // 
            this.lblPackVer.AutoSize = true;
            this.lblPackVer.Location = new System.Drawing.Point(290, 519);
            this.lblPackVer.Name = "lblPackVer";
            this.lblPackVer.Size = new System.Drawing.Size(57, 12);
            this.lblPackVer.TabIndex = 39;
            this.lblPackVer.Text = "使用ver：-";
            // 
            // cboPackVer
            // 
            this.cboPackVer.FormattingEnabled = true;
            this.cboPackVer.Location = new System.Drawing.Point(353, 514);
            this.cboPackVer.Name = "cboPackVer";
            this.cboPackVer.Size = new System.Drawing.Size(121, 20);
            this.cboPackVer.TabIndex = 40;
            // 
            // btnLicenseToggle
            // 
            this.btnLicenseToggle.Location = new System.Drawing.Point(447, 213);
            this.btnLicenseToggle.Name = "btnLicenseToggle";
            this.btnLicenseToggle.Size = new System.Drawing.Size(114, 23);
            this.btnLicenseToggle.TabIndex = 41;
            this.btnLicenseToggle.Text = "ライセンスON/OFF";
            this.btnLicenseToggle.UseVisualStyleBackColor = true;
            this.btnLicenseToggle.Click += new System.EventHandler(this.btnLicenseToggle_Click);
            // 
            // btnExportCsvDay
            // 
            this.btnExportCsvDay.Location = new System.Drawing.Point(447, 242);
            this.btnExportCsvDay.Name = "btnExportCsvDay";
            this.btnExportCsvDay.Size = new System.Drawing.Size(114, 23);
            this.btnExportCsvDay.TabIndex = 42;
            this.btnExportCsvDay.Text = "CSV出力(当日)";
            this.btnExportCsvDay.UseVisualStyleBackColor = true;
            this.btnExportCsvDay.Click += new System.EventHandler(this.btnExportCsvDay_Click);
            // 
            // btnExportCsvMeet
            // 
            this.btnExportCsvMeet.Location = new System.Drawing.Point(447, 271);
            this.btnExportCsvMeet.Name = "btnExportCsvMeet";
            this.btnExportCsvMeet.Size = new System.Drawing.Size(114, 23);
            this.btnExportCsvMeet.TabIndex = 43;
            this.btnExportCsvMeet.Text = "CSV出力(開催別)";
            this.btnExportCsvMeet.UseVisualStyleBackColor = true;
            this.btnExportCsvMeet.Click += new System.EventHandler(this.btnExportCsvMeet_Click);
            // 
            // btnPremium
            // 
            this.btnPremium.Location = new System.Drawing.Point(447, 300);
            this.btnPremium.Name = "btnPremium";
            this.btnPremium.Size = new System.Drawing.Size(114, 23);
            this.btnPremium.TabIndex = 44;
            this.btnPremium.Text = "Premium:OFF";
            this.btnPremium.UseVisualStyleBackColor = true;
            this.btnPremium.Click += new System.EventHandler(this.btnPremium_Click);
            // 
            // btnDiagnostics2
            // 
            this.btnDiagnostics2.Location = new System.Drawing.Point(621, 22);
            this.btnDiagnostics2.Name = "btnDiagnostics2";
            this.btnDiagnostics2.Size = new System.Drawing.Size(93, 23);
            this.btnDiagnostics2.TabIndex = 45;
            this.btnDiagnostics2.Text = "診断/ログ";
            this.btnDiagnostics2.UseVisualStyleBackColor = true;
            this.btnDiagnostics2.Click += new System.EventHandler(this.btnDiagnostics2_Click);
            // 
            // btnExportSupportZip
            // 
            this.btnExportSupportZip.Location = new System.Drawing.Point(621, 57);
            this.btnExportSupportZip.Name = "btnExportSupportZip";
            this.btnExportSupportZip.Size = new System.Drawing.Size(93, 23);
            this.btnExportSupportZip.TabIndex = 46;
            this.btnExportSupportZip.Text = "サポートZip出力";
            this.btnExportSupportZip.UseVisualStyleBackColor = true;
            this.btnExportSupportZip.Click += new System.EventHandler(this.btnExportSupportZip_Click);
            // 
            // btnFixKv
            // 
            this.btnFixKv.Location = new System.Drawing.Point(601, 95);
            this.btnFixKv.Name = "btnFixKv";
            this.btnFixKv.Size = new System.Drawing.Size(113, 23);
            this.btnFixKv.TabIndex = 47;
            this.btnFixKv.Text = "KV修復(一回だけ)";
            this.btnFixKv.UseVisualStyleBackColor = true;
            this.btnFixKv.Click += new System.EventHandler(this.btnFixKv_Click);
            // 
            // btnBrowseJrdbPath
            // 
            this.btnBrowseJrdbPath.Location = new System.Drawing.Point(601, 138);
            this.btnBrowseJrdbPath.Name = "btnBrowseJrdbPath";
            this.btnBrowseJrdbPath.Size = new System.Drawing.Size(113, 23);
            this.btnBrowseJrdbPath.TabIndex = 48;
            this.btnBrowseJrdbPath.Text = "JRDBパス設定";
            this.btnBrowseJrdbPath.UseVisualStyleBackColor = true;
            this.btnBrowseJrdbPath.Click += new System.EventHandler(this.btnBrowseJrdbPath_Click);
            // 
            // btnAttachJrdbTest
            // 
            this.btnAttachJrdbTest.Location = new System.Drawing.Point(601, 167);
            this.btnAttachJrdbTest.Name = "btnAttachJrdbTest";
            this.btnAttachJrdbTest.Size = new System.Drawing.Size(113, 23);
            this.btnAttachJrdbTest.TabIndex = 49;
            this.btnAttachJrdbTest.Text = "JRDBアタッチ/テスト";
            this.btnAttachJrdbTest.UseVisualStyleBackColor = true;
            this.btnAttachJrdbTest.Click += new System.EventHandler(this.btnAttachJrdbTest_Click);
            // 
            // btnMakeJrdbSqlite
            // 
            this.btnMakeJrdbSqlite.Location = new System.Drawing.Point(588, 196);
            this.btnMakeJrdbSqlite.Name = "btnMakeJrdbSqlite";
            this.btnMakeJrdbSqlite.Size = new System.Drawing.Size(148, 23);
            this.btnMakeJrdbSqlite.TabIndex = 0;
            this.btnMakeJrdbSqlite.Text = "JRDB→SQLite作成(簡易)";
            this.btnMakeJrdbSqlite.Click += new System.EventHandler(this.btnMakeJrdbSqlite_Click);
            // 
            // btnOpenFactorDesigner
            // 
            this.btnOpenFactorDesigner.Location = new System.Drawing.Point(588, 242);
            this.btnOpenFactorDesigner.Name = "btnOpenFactorDesigner";
            this.btnOpenFactorDesigner.Size = new System.Drawing.Size(148, 23);
            this.btnOpenFactorDesigner.TabIndex = 50;
            this.btnOpenFactorDesigner.Text = "ファクター設計（管理者）";
            this.btnOpenFactorDesigner.UseVisualStyleBackColor = true;
            this.btnOpenFactorDesigner.Visible = false;
            this.btnOpenFactorDesigner.Click += new System.EventHandler(this.btnOpenFactorDesigner_Click);
            // 
            // cboFactor
            // 
            this.cboFactor.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFactor.FormattingEnabled = true;
            this.cboFactor.Location = new System.Drawing.Point(593, 286);
            this.cboFactor.Name = "cboFactor";
            this.cboFactor.Size = new System.Drawing.Size(121, 20);
            this.cboFactor.TabIndex = 51;
            // 
            // btnRunFactor
            // 
            this.btnRunFactor.Location = new System.Drawing.Point(593, 312);
            this.btnRunFactor.Name = "btnRunFactor";
            this.btnRunFactor.Size = new System.Drawing.Size(121, 23);
            this.btnRunFactor.TabIndex = 52;
            this.btnRunFactor.Text = "ファクター実行";
            this.btnRunFactor.UseVisualStyleBackColor = true;
            this.btnRunFactor.Click += new System.EventHandler(this.btnRunFactor_Click);
            // 
            // btnAssembleScores
            // 
            this.btnAssembleScores.Location = new System.Drawing.Point(568, 350);
            this.btnAssembleScores.Name = "btnAssembleScores";
            this.btnAssembleScores.Size = new System.Drawing.Size(146, 34);
            this.btnAssembleScores.TabIndex = 53;
            this.btnAssembleScores.Text = "合成→scores（本実装）";
            this.btnAssembleScores.UseVisualStyleBackColor = true;
            this.btnAssembleScores.Click += new System.EventHandler(this.btnAssembleScores_Click);
            // 
            // btnUseProVer
            // 
            this.btnUseProVer.Location = new System.Drawing.Point(568, 390);
            this.btnUseProVer.Name = "btnUseProVer";
            this.btnUseProVer.Size = new System.Drawing.Size(146, 32);
            this.btnUseProVer.TabIndex = 54;
            this.btnUseProVer.Text = "使用verをproに切替";
            this.btnUseProVer.UseVisualStyleBackColor = true;
            this.btnUseProVer.Click += new System.EventHandler(this.btnUseProVer_Click);
            // 
            // dgvFactorMix
            // 
            this.dgvFactorMix.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.AllCells;
            this.dgvFactorMix.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvFactorMix.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.FactorCode,
            this.UseRgs,
            this.WeightRgs,
            this.UseAas,
            this.WeightAas});
            this.dgvFactorMix.Location = new System.Drawing.Point(296, 572);
            this.dgvFactorMix.MultiSelect = false;
            this.dgvFactorMix.Name = "dgvFactorMix";
            this.dgvFactorMix.RowTemplate.Height = 21;
            this.dgvFactorMix.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.CellSelect;
            this.dgvFactorMix.Size = new System.Drawing.Size(418, 150);
            this.dgvFactorMix.TabIndex = 55;
            // 
            // FactorCode
            // 
            this.FactorCode.Frozen = true;
            this.FactorCode.HeaderText = "FactorCode";
            this.FactorCode.Name = "FactorCode";
            this.FactorCode.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.FactorCode.Width = 70;
            // 
            // UseRgs
            // 
            this.UseRgs.FalseValue = "False";
            this.UseRgs.Frozen = true;
            this.UseRgs.HeaderText = "UseRGS";
            this.UseRgs.Name = "UseRgs";
            this.UseRgs.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.UseRgs.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.UseRgs.TrueValue = "True";
            this.UseRgs.Width = 73;
            // 
            // WeightRgs
            // 
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle1.NullValue = "1.00";
            this.WeightRgs.DefaultCellStyle = dataGridViewCellStyle1;
            this.WeightRgs.Frozen = true;
            this.WeightRgs.HeaderText = "W(RGS)";
            this.WeightRgs.Name = "WeightRgs";
            this.WeightRgs.Width = 70;
            // 
            // UseAas
            // 
            this.UseAas.FalseValue = "False";
            this.UseAas.HeaderText = "UseAAS";
            this.UseAas.Name = "UseAas";
            this.UseAas.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.UseAas.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.UseAas.TrueValue = "True";
            this.UseAas.Width = 73;
            // 
            // WeightAas
            // 
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle2.NullValue = "1.00";
            this.WeightAas.DefaultCellStyle = dataGridViewCellStyle2;
            this.WeightAas.HeaderText = "W(AAS)";
            this.WeightAas.Name = "WeightAas";
            this.WeightAas.Width = 70;
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1472, 928);
            this.Controls.Add(this.dgvFactorMix);
            this.Controls.Add(this.btnUseProVer);
            this.Controls.Add(this.btnAssembleScores);
            this.Controls.Add(this.btnRunFactor);
            this.Controls.Add(this.cboFactor);
            this.Controls.Add(this.btnOpenFactorDesigner);
            this.Controls.Add(this.btnMakeJrdbSqlite);
            this.Controls.Add(this.btnAttachJrdbTest);
            this.Controls.Add(this.btnBrowseJrdbPath);
            this.Controls.Add(this.btnFixKv);
            this.Controls.Add(this.btnExportSupportZip);
            this.Controls.Add(this.btnDiagnostics2);
            this.Controls.Add(this.btnPremium);
            this.Controls.Add(this.btnExportCsvMeet);
            this.Controls.Add(this.btnExportCsvDay);
            this.Controls.Add(this.btnLicenseToggle);
            this.Controls.Add(this.cboPackVer);
            this.Controls.Add(this.lblPackVer);
            this.Controls.Add(this.btnSelectPackVer);
            this.Controls.Add(this.trackBarAlpha);
            this.Controls.Add(this.lblAlphaVal);
            this.Controls.Add(this.btnCalcAAS);
            this.Controls.Add(this.btnCalcRGS);
            this.Controls.Add(this.btnLoadFactorPack);
            this.Controls.Add(this.btnCheckJRDB);
            this.Controls.Add(this.btnBuildEntryMap);
            this.Controls.Add(this.btnOddsSnapDiag);
            this.Controls.Add(this.numOddsSnapSec);
            this.Controls.Add(this.btnOddsSnapStop);
            this.Controls.Add(this.btnOddsSnapStart);
            this.Controls.Add(this.btnScoresDummy);
            this.Controls.Add(this.btnOddsInit);
            this.Controls.Add(this.btnMakeMarks);
            this.Controls.Add(this.nudAlpha);
            this.Controls.Add(this.btnSaveScores);
            this.Controls.Add(this.btnOddsSnap);
            this.Controls.Add(this.btnBuildRecent);
            this.Controls.Add(this.btnOpenDayList);
            this.Controls.Add(this.btnRefreshOddsResults);
            this.Controls.Add(this.btnRunDaily);
            this.Controls.Add(this.btnOpenLog);
            this.Controls.Add(this.btnDiagInternal);
            this.Controls.Add(this.btnOneClickDay);
            this.Controls.Add(this.btnSaveOdds);
            this.Controls.Add(this.btnSaveResult);
            this.Controls.Add(this.btnCreatePhaseB);
            this.Controls.Add(this.btnJVInit);
            this.Controls.Add(this.btnCheckUI);
            this.Controls.Add(this.btnUpsertRace);
            this.Controls.Add(this.btnDiagnose);
            this.Controls.Add(this.btnCountRaRaw);
            this.Controls.Add(this.btnSaveRAAll);
            this.Controls.Add(this.btnSaveRA);
            this.Controls.Add(this.btnMakeRaceHdr);
            this.Controls.Add(this.btnInitApp);
            this.Controls.Add(this.btnCreateSchema);
            this.Controls.Add(this.btnDbTest);
            this.Controls.Add(this.btnRaDay);
            this.Controls.Add(this.dgvMarks);
            this.Name = "Form1";
            this.Text = "Form1";
            this.Load += new System.EventHandler(this.Form1_Load);
            this.Click += new System.EventHandler(this.Form1_Click);
            ((System.ComponentModel.ISupportInitialize)(this.nudAlpha)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMarks)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numOddsSnapSec)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBarAlpha)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFactorMix)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnRaDay;
        private System.Windows.Forms.Button btnDbTest;
        private System.Windows.Forms.Button btnCreateSchema;
        private System.Windows.Forms.Button btnInitApp;
        private System.Windows.Forms.Button btnMakeRaceHdr;
        private System.Windows.Forms.Button btnSaveRA;
        private System.Windows.Forms.Button btnSaveRAAll;
        private System.Windows.Forms.Button btnCountRaRaw;
        private System.Windows.Forms.Button btnDiagnose;
        private System.Windows.Forms.Button btnUpsertRace;
        private System.Windows.Forms.Button btnCheckUI;
        private System.Windows.Forms.Button btnJVInit;
        private System.Windows.Forms.Button btnCreatePhaseB;
        private System.Windows.Forms.Button btnSaveResult;
        private System.Windows.Forms.Button btnSaveOdds;
        private System.Windows.Forms.Button btnOneClickDay;
        private System.Windows.Forms.Button btnDiagInternal;
        private System.Windows.Forms.Button btnOpenLog;
        private System.Windows.Forms.Button btnRunDaily;
        private System.Windows.Forms.Button btnRefreshOddsResults;
        private System.Windows.Forms.Button btnOpenDayList;
        private System.Windows.Forms.Button btnBuildRecent;
        private System.Windows.Forms.Button btnOddsSnap;
        private System.Windows.Forms.Button btnSaveScores;
        private System.Windows.Forms.NumericUpDown nudAlpha;
        private System.Windows.Forms.Button btnMakeMarks;
        private System.Windows.Forms.DataGridView dgvMarks;
        private System.Windows.Forms.Button btnOddsInit;
        private System.Windows.Forms.Button btnScoresDummy;
        private System.Windows.Forms.Button btnOddsSnapStart;
        private System.Windows.Forms.Button btnOddsSnapStop;
        private System.Windows.Forms.NumericUpDown numOddsSnapSec;
        private System.Windows.Forms.Button btnOddsSnapDiag;
        private System.Windows.Forms.Button btnBuildEntryMap;
        private System.Windows.Forms.Button btnCheckJRDB;
        private System.Windows.Forms.Button btnLoadFactorPack;
        private System.Windows.Forms.Button btnCalcRGS;
        private System.Windows.Forms.Button btnCalcAAS;
        private System.Windows.Forms.Label lblAlphaVal;
        private System.Windows.Forms.TrackBar trackBarAlpha;
        private System.Windows.Forms.Button btnSelectPackVer;
        private System.Windows.Forms.Label lblPackVer;
        private System.Windows.Forms.ComboBox cboPackVer;
        private System.Windows.Forms.Button btnLicenseToggle;
        private System.Windows.Forms.Button btnExportCsvDay;
        private System.Windows.Forms.Button btnExportCsvMeet;
        private System.Windows.Forms.Button btnPremium;
        private System.Windows.Forms.Button btnDiagnostics2;
        private System.Windows.Forms.Button btnExportSupportZip;
        private System.Windows.Forms.Button btnFixKv;
        private System.Windows.Forms.Button btnBrowseJrdbPath;
        private System.Windows.Forms.Button btnAttachJrdbTest;
        private System.Windows.Forms.Button btnMakeJrdbSqlite;
        private System.Windows.Forms.Button btnOpenFactorDesigner;
        private System.Windows.Forms.ComboBox cboFactor;
        private System.Windows.Forms.Button btnRunFactor;
        private System.Windows.Forms.Button btnAssembleScores;
        private System.Windows.Forms.Button btnUseProVer;
        private System.Windows.Forms.DataGridView dgvFactorMix;
        private System.Windows.Forms.DataGridViewTextBoxColumn FactorCode;
        private System.Windows.Forms.DataGridViewCheckBoxColumn UseRgs;
        private System.Windows.Forms.DataGridViewTextBoxColumn WeightRgs;
        private System.Windows.Forms.DataGridViewCheckBoxColumn UseAas;
        private System.Windows.Forms.DataGridViewTextBoxColumn WeightAas;
    }
}

