using JVDTLabLib;
using Rgsapp.Data;
using Rgsapp.Engine;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Diagnostics; // [ADD]
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Rgsapp
{
    public partial class Form1 : Form
    {
        // ====== UI: 日付選択 ======
        private DateTimePicker dtpYmd;

        // ★貼り付け①：ファクター選択用の型と保持
        // ▼ ここから Form1 クラス内に追加（または置き換え）
        private sealed class FactorItem
        {
            public string Code { get; set; }     // 例: "fav_rate"
            public string Display { get; set; }  // 例: "人気度(試作)"
            public string Sql { get; set; }      // 実行するSQL
            public override string ToString() => Display ?? Code;
        }

        // ファクター一覧を保持（コンボのデータソース）
        private readonly List<FactorItem> _factors = new List<FactorItem>();
        // ▲ ここまで



        // [ADD] ログ同期
        private static readonly object _logSync = new object();

        // ====== 設定 ======
        private const string DefaultSid = "ROIHORSE/RGSAPP/RGS Analyzer/1.0.0";
        private JVLinkClass jv;
        private static int _isDailyRunning = 0;
        private static int _isSavingRA = 0;

        // [ADD] JVClose を安全に呼ぶ
        private static void SafeJVClose(JVLinkClass j)
        {

            try { if (j != null) j.JVClose(); } catch { /* 無視 */ }
        }

        // [ADD] JVエラーコードの簡易ヒント（推定）
        private static string JvErrorToHint(int rc)
        {
            switch (rc)
            {
                case -301: return "JVInit未実行/失敗の可能性";
                case -302: return "パラメータ不正の可能性（FromTime形式/オプション）";
                case -303: return "Open済み/別プロセス使用中/該当期間にデータ無しの可能性";
                case -304: return "認証失敗/通信不可の可能性";
                default: return "詳細不明";
            }
        }
        public Form1()
        {
            InitializeComponent();
            EnsureAdminControls();
            var btn = this.Controls.Find("btnOpenFactorDesigner", true);
            if (btn.Length > 0)
            {
                var b = btn[0];
                b.Visible = true;
                b.BringToFront();
                b.Location = new System.Drawing.Point(this.ClientSize.Width - b.Width - 20, 20);
                b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            }
            // ★貼り付け②：Designer上の cboFactor / btnRunFactor を見つけて初期化
            var cbo = FindByNameDeep(this, "cboFactor") as ComboBox;
            if (cbo != null)
            {
                cbo.DropDownStyle = ComboBoxStyle.DropDownList;
                LoadFactorsIntoCombo(cbo); // ← 起動時に一覧を流し込む
            }

            var btnRunFactor = FindByNameDeep(this, "btnRunFactor") as Button;
            if (btnRunFactor != null)
            {
                btnRunFactor.Click -= btnRunFactor_Click;
                btnRunFactor.Click += btnRunFactor_Click;

                // ざっくり配置を補助（任意）：日付ピッカーの右に並べたい時の例
                if (dtpYmd != null)
                {
                    btnRunFactor.Location = new Point(dtpYmd.Right + 8 + 240, dtpYmd.Top - 2); // 適当に右へ
                }
            }

            // 既存：日付ピッカー＆ワンボタン（そのまま）
            if (dtpYmd == null)
            {
                var btnOne = FindByNameDeep(this, "btnOneClickDay") as Button;
                if (btnOne != null)
                {
                    btnOne.Click -= btnOneClickDay_Click;
                    btnOne.Click += btnOneClickDay_Click;
                }
                else
                {
                    MessageBox.Show("btnOneClickDay が見つかりません。デザイナで Name=btnOneClickDay を確認してください。");
                }

                dtpYmd = new DateTimePicker
                {
                    Name = "dtpYmd",
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "yyyyMMdd",
                    Value = DateTime.Today,
                    Location = new Point(12, 12),
                    Size = new Size(120, 24)
                };
                this.Controls.Add(dtpYmd);

                var btnRun = FindByNameDeep(this, "btnRunDaily") as Button;
                if (btnRun == null)
                {
                    btnRun = new Button
                    {
                        Name = "btnRunDaily",
                        Text = "ワンボタン実行",
                        Location = new Point(dtpYmd.Right + 8, dtpYmd.Top - 2),
                        Size = new Size(120, 24)
                    };
                    this.Controls.Add(btnRun);
                }
                btnRun.Click -= btnRunDaily_Click;
                btnRun.Click += btnRunDaily_Click;
            }

            // === αスライダー（0～100, 既定60） ===


            // DBから読み込んで反映
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureKv(con);

                    double a = LoadAlphaFromKv(con);     // 0.0～1.0
                    int v = (int)Math.Round(a * 100.0);
                    v = Math.Max(trackBarAlpha.Minimum, Math.Min(trackBarAlpha.Maximum, v));

                    trackBarAlpha.Value = v;             // ← ここで ValueChanged も発火
                    lblAlphaVal.Text = $"α={a:0.00}";
                }
            }
            catch { /* 起動直後の読み込み失敗は無視でOK */ }




        }




        // [ADD] ログ出力（rgs.log）
        private void Log(string msg)
        {
            try
            {
                var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rgs.log");
                var line = string.Format("{0:yyyy-MM-dd HH:mm:ss.fff} [T{1}] {2}",
                    DateTime.Now, Thread.CurrentThread.ManagedThreadId, msg ?? "");
                lock (_logSync)
                {
                    File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { /* ログ書き込み失敗は握りつぶす */ }
        }

        // [ADD] 追加ボタン：内蔵診断
        private void btnDiagInternal_Click(object sender, EventArgs e)
        {
            try { RunInternalDiagnostics(); }
            catch (Exception ex)
            {
                MessageBox.Show("内蔵診断でエラー: " + ex.Message, "内蔵診断",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Log("[DiagButtonError] " + ex);
            }
        }

        // [ADD] 追加ボタン：ログを開く
        private void btnOpenLog_Click(object sender, EventArgs e)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string path = System.IO.Path.Combine(baseDir, "rgs.log");

            try
            {
                // 1) なければ作る（空でOK）
                if (!System.IO.File.Exists(path))
                {
                    System.IO.File.WriteAllText(path, "", Encoding.UTF8);
                }

                // 2) まず Notepad で開く（最も確実）
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "notepad.exe",
                    Arguments = "\"" + path + "\"",
                    UseShellExecute = true,              // シェル経由にする
                    WorkingDirectory = baseDir,
                };
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex1)
            {
                try
                {
                    // 3) フォールバック：既定アプリで開く
                    var psi2 = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = path,
                        UseShellExecute = true
                    };
                    System.Diagnostics.Process.Start(psi2);
                }
                catch (Exception ex2)
                {
                    // 4) 最終手段：エクスプローラでファイルを選択状態で開く
                    try
                    {
                        System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\"");
                    }
                    catch { /* 無視 */ }

                    MessageBox.Show(
                        "ログを開けませんでした。\n" +
                        "path=" + path + "\n\n" +
                        "1st: " + ex1.Message + "\n" +
                        "2nd: " + ex2.Message,
                        "ログを開く", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Log("[OpenLogError] " + ex1 + " / " + ex2);
                }
            }
        }

        // ====== DB パス/接続文字列 ======
        private static string GetDbPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jvd_empty.db");
        }
        // ★Form1.cs 内：接続文字列（置き換え）
        private static string GetConnString()
        {
            // BusyTimeout=5000 を明示。WAL + NORMAL はそのまま。
            return "Data Source=" + GetDbPath() + ";" +
                   "Version=3;Cache=Shared;Journal Mode=WAL;Synchronous=NORMAL;" +
                   "BusyTimeout=5000;";
        }

        private static void EnsureCreateRaRawTable(SQLiteConnection con)
        {
            using (var c = con.CreateCommand())
            {
                c.CommandText = @"
CREATE TABLE IF NOT EXISTS ra_raw(
  id   TEXT PRIMARY KEY,
  ymd  TEXT NOT NULL,
  file TEXT,
  ts   TEXT,
  raw  TEXT NOT NULL
);";
                c.ExecuteNonQuery();
            }
        }

        // === KVスキーマを key/val に統一（k/v→key/valへ一度だけ移行） ===
        private static void EnsureKvUnified(SQLiteConnection con)
        {
            using (var c = con.CreateCommand())
            {
                c.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='kv';";
                bool exists = c.ExecuteScalar() != null;
                if (!exists)
                {
                    c.CommandText = "CREATE TABLE kv(key TEXT PRIMARY KEY, val TEXT);";
                    c.ExecuteNonQuery();
                    return;
                }

                c.CommandText = "PRAGMA table_info(kv);";
                var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var r = c.ExecuteReader())
                    while (r.Read()) cols.Add(Convert.ToString(r["name"]));

                if (cols.Contains("key") && cols.Contains("val")) return; // 既に統一済み

                if (cols.Contains("k") && cols.Contains("v"))
                {
                    using (var tx = con.BeginTransaction())
                    using (var m = con.CreateCommand())
                    {
                        m.Transaction = tx;
                        m.CommandText = "CREATE TABLE IF NOT EXISTS kv_new(key TEXT PRIMARY KEY, val TEXT);";
                        m.ExecuteNonQuery();

                        m.CommandText = "INSERT OR IGNORE INTO kv_new(key,val) SELECT k, v FROM kv;";
                        m.ExecuteNonQuery();

                        m.CommandText = "DROP TABLE kv;";
                        m.ExecuteNonQuery();

                        m.CommandText = "ALTER TABLE kv_new RENAME TO kv;";
                        m.ExecuteNonQuery();
                        tx.Commit();
                    }
                    return;
                }

                // 不明な構成 → 最低限の列を追加
                using (var m = con.CreateCommand())
                {
                    if (!cols.Contains("key"))
                    {
                        m.CommandText = "ALTER TABLE kv ADD COLUMN key TEXT;";
                        m.ExecuteNonQuery();
                    }
                    if (!cols.Contains("val"))
                    {
                        m.CommandText = "ALTER TABLE kv ADD COLUMN val TEXT;";
                        m.ExecuteNonQuery();
                    }
                }
            }
        }
        private static void EnsureKv(SQLiteConnection con)
        {
            EnsureKvUnified(con);
        }

        // 以降は「key/val」固定で参照
        private static string GetSid(SQLiteConnection con)
        {
            EnsureKvUnified(con);
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "SELECT val FROM kv WHERE key='sid' LIMIT 1;";
                var v = cmd.ExecuteScalar();
                return (v != null && v != DBNull.Value) ? v.ToString() : DefaultSid;
            }
        }

        private static void EnsureRaRawTable(SQLiteConnection con)
        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS ra_raw(
  id   TEXT PRIMARY KEY,
  ymd  TEXT NOT NULL,
  file TEXT,
  ts   TEXT,
  raw  TEXT NOT NULL
);";
                cmd.ExecuteNonQuery();
            }
        }


        // ====== ヘルパー ======
        private string GetTargetYmd()
        {
            var picker = dtpYmd ?? (FindByNameDeep(this, "dtpYmd") as DateTimePicker);
            return (picker != null) ? picker.Value.ToString("yyyyMMdd") : DateTime.Today.ToString("yyyyMMdd");
        }
        // ★ 追加：当日全レースを確実に拾うため、木曜確定配信を跨ぐ fromtime を作る
        private static string CalcFromTimeForRA(string ymd)
        {
            if (string.IsNullOrEmpty(ymd) || ymd.Length != 8) return "00000000000000";
            // 目安：対象日-5日（木曜配信を確実に包含）
            var d = DateTime.ParseExact(ymd, "yyyyMMdd", null).AddDays(-5).Date;
            return d.ToString("yyyyMMdd") + "000000";
        }


        private static string Sha1Hex(string s)
        {
            using (var sha1 = SHA1.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(s);
                var hash = sha1.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        } // .NET Framework でも使えるスライス比較（割り当てなし）
        private static bool SliceEquals(string s, int index, string token)
        {
            if (s == null || token == null) return false;
            if (index < 0 || s.Length - index < token.Length) return false;
            return string.CompareOrdinal(s, index, token, 0, token.Length) == 0;
        } // === DBNull を安全に 0 / 空文字 に直す共通関数（追加） ===
        private static int SafeToInt(object o) => (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
        private static long SafeToLong(object o) => (o == null || o == DBNull.Value) ? 0L : Convert.ToInt64(o);
        private static double SafeToDouble(object o) => (o == null || o == DBNull.Value) ? 0.0 : Convert.ToDouble(o);
        private static string SafeToString(object o) => (o == null || o == DBNull.Value) ? "" : Convert.ToString(o);



        // 旧：先頭120文字から8連数字を拾う（保険で残す）
        private static bool TryGetRaYmd(string ra, out string ymd)
        {
            ymd = "";
            if (string.IsNullOrEmpty(ra) || !ra.StartsWith("RA")) return false;

            int head = ra.Length;  // ← 120 ではなく全文
            for (int i = 0; i <= head - 8; i++)
            {
                bool allDigits = true;
                for (int j = 0; j < 8; j++)
                {
                    char c = ra[i + j];
                    if (c < '0' || c > '9') { allDigits = false; break; }
                }
                if (!allDigits) continue;

                string cand = ra.Substring(i, 8);
                if (cand[0] == '2' && cand[1] == '0')
                {
                    ymd = cand;
                    return true;
                }
            }
            return false;
        }
        // === RA専用ヘッダパーサ ===============================================
        // 形式: "RA? + [データ作成年月日:8] + [施行年月日:8] + [場:2] + [R:2] + ..."
        // 例 :  RA7 20250818 20250817 01 08 ...
        private static bool TryParseRaHeader(string raw, out string ymd, out string jyo, out int raceNo)
        {
            ymd = ""; jyo = ""; raceNo = 0;
            if (string.IsNullOrEmpty(raw) || !raw.StartsWith("RA")) return false;

            // 必要長さ: 先頭3 + 作成日8 + 施行日8 + 場2 + R2
            int need = 3 + 8 + 8 + 2 + 2;
            if (raw.Length < need) return false;

            // 施行年月日 = 先頭"RA?"の直後の8桁（作成日のさらに次の8桁）
            string y = raw.Substring(3 + 8, 8);
            string j = raw.Substring(3 + 8 + 8, 2);
            string r = raw.Substring(3 + 8 + 8 + 2, 2);

            if (!(y.StartsWith("20")
                  && int.TryParse(j, out var jn) && jn >= 1 && jn <= 10
                  && int.TryParse(r, out var rn) && rn >= 1 && rn <= 18))
                return false;

            ymd = y; jyo = j; raceNo = rn;
            return true;
        }


        // NEW：レースキー12桁（YYYYMMDD + 場(2) + R(2)）から開催日を推定
        // NEW：レースキー12桁（YYYYMMDD + 場(2) + R(2)）から開催日を推定（RAヘッダ優先）
        private static bool TryGetYmdViaRaceKeyScan(string ra, out string ymdOut)
        {
            ymdOut = "";
            if (string.IsNullOrEmpty(ra) || !ra.StartsWith("RA")) return false;

            // まずは RA 専用ヘッダで確定させる（最も信頼できる）
            if (TryParseRaHeader(ra, out var y, out _, out _))
            {
                ymdOut = y;
                return true;
            }

            // フォールバック（念のため従来の総当たりも残す）
            int head = ra.Length;
            for (int i = 0; i <= head - 12; i++)
            {
                bool allDigits = true;
                for (int j = 0; j < 12; j++)
                {
                    char c = ra[i + j];
                    if (c < '0' || c > '9') { allDigits = false; break; }
                }
                if (!allDigits) continue;

                string cand12 = ra.Substring(i, 12);
                string y8 = cand12.Substring(0, 8);
                string jyo = cand12.Substring(8, 2);
                string rn = cand12.Substring(10, 2);

                if (y8.StartsWith("20")
                    && int.TryParse(jyo, out var jn) && jn >= 1 && jn <= 10
                    && int.TryParse(rn, out var rr) && rr >= 1 && rr <= 18)
                { ymdOut = y8; return true; }
            }
            return false;
        }



        // ====== 生データから当日分の全レースキーを抽出（重複除去） ======
        private class RaceKeyInfo
        {
            public string RaceKey;
            public string Jyo;
            public int RaceNo;
        }

        private static List<RaceKeyInfo> FindRaceKeysAll(string raw, string ymd)
        {
            var list = new List<RaceKeyInfo>();
            if (string.IsNullOrEmpty(raw) || string.IsNullOrEmpty(ymd) || ymd.Length != 8) return list;

            var seen = new HashSet<string>();

            // ① これまでどおりの 12連番 (YYYYMMDDJJRR) も試す
            for (int i = 0; i <= raw.Length - 12; i++)
            {
                // 12連続数字か？
                bool digits = true;
                for (int j = 0; j < 12; j++)
                {
                    char c = raw[i + j];
                    if (c < '0' || c > '9') { digits = false; break; }
                }
                if (!digits) continue;

                if (!SliceEquals(raw, i, ymd)) continue;

                string jyo = raw.Substring(i + 8, 2);
                string rnStr = raw.Substring(i + 10, 2);

                if (int.TryParse(jyo, out int jn) && jn >= 1 && jn <= 10 &&
                    int.TryParse(rnStr, out int rn) && rn >= 1 && rn <= 18)
                {
                    string rk = ymd + jyo + rnStr;
                    if (seen.Add(rk))
                        list.Add(new RaceKeyInfo { RaceKey = rk, Jyo = jyo, RaceNo = rn });
                }
            }

            // ② RA特有の“YYYYMMDDの後に JJKKDDRR が続く”パターンに対応
            //    → JJ(場) と RR(レース) を採用して race_key を作る
            for (int i = 0; i <= raw.Length - 8; i++)
            {
                if (!SliceEquals(raw, i, ymd)) continue;

                // ymdの直後～40文字以内で“数字8個(JJKKDDRR)”を拾う（区切りや別数字が混ざっててもOK）
                var sb8 = new StringBuilder(8);
                for (int k = i + 8; k < Math.Min(i + 8 + 40, raw.Length) && sb8.Length < 8; k++)
                {
                    char c = raw[k];
                    if (c >= '0' && c <= '9') sb8.Append(c);
                }
                if (sb8.Length != 8) continue;

                string jyo2 = sb8.ToString(0, 2);
                string rn2 = sb8.ToString(6, 2); // ← 最後の2桁が「レース番号」

                if (int.TryParse(jyo2, out int j2) && j2 >= 1 && j2 <= 10 &&
                    int.TryParse(rn2, out int r2) && r2 >= 1 && r2 <= 18)
                {
                    string rk = ymd + jyo2 + rn2;
                    if (seen.Add(rk))
                        list.Add(new RaceKeyInfo { RaceKey = rk, Jyo = jyo2, RaceNo = r2 });
                }
            }

            return list;
        }
        // ===== 差し替え END =====



        // === 追加：filename からも race_key を推定する（rawで見つからないときの保険） ===
        private static bool TryRaceKeyFromFilename(string filename, string ymd,
            out string raceKey, out string jyo, out int raceNo)
        {
            raceKey = ""; jyo = ""; raceNo = 0;
            if (string.IsNullOrEmpty(filename) || string.IsNullOrEmpty(ymd) || ymd.Length != 8)
                return false;

            // ファイル名から数字だけ抽出して走査（例: "...RA_20250817_0101..." を想定）
            var digits = new string(filename.Where(char.IsDigit).ToArray());

            // 既存ロジック（12桁 or "MMDDJJRR"）をそのまま再利用
            return TryExtractRaceKey(digits, ymd, out raceKey, out jyo, out raceNo);
        }

        // === 追加：filename を使うフォールバック版 ===
        private static List<RaceKeyInfo> FindRaceKeysAll(string raw, string ymd, string filename)
        {
            // まずは従来どおり raw から全部拾う
            var list = FindRaceKeysAll(raw, ymd);
            if (list.Count > 0) return list;

            // rawで見つからない場合の保険：filenameから1件でも回収
            if (TryRaceKeyFromFilename(filename, ymd, out var rk, out var j, out var no))
            {
                list.Add(new RaceKeyInfo { RaceKey = rk, Jyo = j, RaceNo = no });
            }
            return list;
        }

        // === 生テキスト1行から race_key を1つ抽出（連結12桁 or “MMDDJJRR”の両方に対応） ===
        private static bool TryExtractRaceKey(string raw, string ymd, out string raceKey, out string jyo, out int raceNo)
        {
            raceKey = ""; jyo = ""; raceNo = 0;
            if (string.IsNullOrEmpty(raw) || string.IsNullOrEmpty(ymd) || ymd.Length != 8) return false;

            // 1) まずは素直に 12連続数字（YYYYMMDDJJRR）を探す
            int head12 = Math.Min(raw.Length, 200);
            for (int i = 0; i <= head12 - 12; i++)
            {
                bool digits = true;
                for (int j = 0; j < 12; j++)
                {
                    char c = raw[i + j];
                    if (c < '0' || c > '9') { digits = false; break; }
                }
                if (!digits) continue;

                // 先頭8桁が ymd、続く2桁=場、末尾2桁=R
                if (SliceEquals(raw, i, ymd))
                {
                    string jyo2 = raw.Substring(i + 8, 2);
                    string rn2 = raw.Substring(i + 10, 2);
                    if (int.TryParse(jyo2, out int jn) && jn >= 1 && jn <= 10 &&
                        int.TryParse(rn2, out int rn) && rn >= 1 && rn <= 18)
                    {
                        raceKey = ymd + jyo2 + rn2;
                        jyo = jyo2; raceNo = rn;
                        return true;
                    }
                }
            }

            // 2) フォールバック：RA でよく出る “MMDDJJRR” を探して、YYYY を先頭に付与
            string md = ymd.Substring(4, 4); // 例: 20250817 -> "0817"
            int head8 = Math.Min(raw.Length, 200);
            for (int i = 0; i <= head8 - 8; i++)
            {
                // 8連続数字か？
                bool digits = true;
                for (int j = 0; j < 8; j++)
                {
                    char c = raw[i + j];
                    if (c < '0' || c > '9') { digits = false; break; }
                }
                if (!digits) continue;

                // 最初の4桁が MMDD と一致？
                if (raw[i] == md[0] && raw[i + 1] == md[1] && raw[i + 2] == md[2] && raw[i + 3] == md[3])
                {
                    string jyo2 = raw.Substring(i + 4, 2);
                    string rn2 = raw.Substring(i + 6, 2);
                    if (int.TryParse(jyo2, out int jn) && jn >= 1 && jn <= 10 &&
                        int.TryParse(rn2, out int rn) && rn >= 1 && rn <= 18)
                    {
                        raceKey = ymd + jyo2 + rn2; // YYYY + MMDD + JJRR
                        jyo = jyo2; raceNo = rn;
                        return true;
                    }
                }
            }
            return false;
        }


        // ====== ymd補正：初回のみ ======
        private void FixRaRawYmdOnceVerbose()
        {
            var dbPath = GetDbPath();
            var cs = GetConnString();

            using (var con = new SQLiteConnection(cs))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;

                    cmd.CommandText = @"
WITH s AS (
  SELECT
    COUNT(*) AS total,
    IFNULL(SUM(CASE WHEN length(trim(ymd))=8  THEN 1 ELSE 0 END),0) AS ok8,
    IFNULL(SUM(CASE WHEN length(trim(ymd))=9  THEN 1 ELSE 0 END),0) AS bad9,
    IFNULL(SUM(CASE WHEN length(trim(ymd))=10 THEN 1 ELSE 0 END),0) AS bad10,
    IFNULL(SUM(CASE WHEN length(trim(ymd))>10 THEN 1 ELSE 0 END),0) AS badgt
  FROM ra_raw
)
SELECT total, ok8, bad9, bad10, badgt FROM s;
";
                    int total = 0, ok8 = 0, bad9 = 0, bad10 = 0, badgt = 0;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            total = SafeToInt(rd[0]);
                            ok8 = SafeToInt(rd[1]);
                            bad9 = SafeToInt(rd[2]);
                            bad10 = SafeToInt(rd[3]);
                            badgt = SafeToInt(rd[4]);
                        }
                    }


                    cmd.CommandText = @"
UPDATE ra_raw
   SET ymd = substr(trim(ymd), length(trim(ymd)) - 7, 8)
 WHERE ymd IS NOT NULL
   AND length(trim(ymd)) <> 8
   AND trim(ymd) GLOB '[0-9]*';";
                    int upd1 = cmd.ExecuteNonQuery();

                    cmd.CommandText = @"UPDATE ra_raw SET ymd = substr(ymd,2,8)
                                 WHERE length(ymd)=9 AND ymd GLOB '[0-9]*';";
                    int upd2 = cmd.ExecuteNonQuery();

                    cmd.CommandText = @"UPDATE ra_raw SET ymd = substr(ymd,3,8)
                                 WHERE length(ymd)=10 AND ymd GLOB '[0-9]*';";
                    int upd3 = cmd.ExecuteNonQuery();

                    tx.Commit();

                    MessageBox.Show(
                        "ra_raw ymd 長さ補正 実行\n" +
                        "DB: " + dbPath + "\n" +
                        string.Format("事前: total={0}, OK(8桁)={1}, 9桁={2}, 10桁={3}, >10桁={4}\n", total, ok8, bad9, bad10, badgt) +
                        string.Format("更新: upd1={0}, upd2={1}, upd3={2}\n", upd1, upd2, upd3) +
                        "→ 以後は自動再実行しません（kv.ymd_fixed=1）。",
                        "ymd補正", MessageBoxButtons.OK, MessageBoxIcon.Information
                    );
                }
            }
        }

        private void FixRaRawYmdFromRaceKeyOnceVerbose()
        {
            var cs = GetConnString();
            int scanned = 0, updated = 0, skipped = 0;

            using (var con = new SQLiteConnection(cs))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = @"
WITH recent AS (
  SELECT id, ymd, raw
    FROM ra_raw
   WHERE ymd >= strftime('%Y%m%d', date('now','-120 day'))
)
SELECT id, ymd, raw FROM recent;";
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            scanned++;
                            string id = Convert.ToString(rd["id"]);
                            string ymd = Convert.ToString(rd["ymd"]);
                            string raw = Convert.ToString(rd["raw"]);

                            string y2;
                            if (TryGetYmdViaRaceKeyScan(raw, out y2))
                            {
                                if (!string.IsNullOrEmpty(y2) && y2 != ymd)
                                {
                                    using (var u = con.CreateCommand())
                                    {
                                        u.Transaction = tx;
                                        u.CommandText = "UPDATE ra_raw SET ymd=@y WHERE id=@id;";
                                        u.Parameters.AddWithValue("@y", y2);
                                        u.Parameters.AddWithValue("@id", id);
                                        updated += u.ExecuteNonQuery();
                                    }
                                }
                                else skipped++;
                            }
                            else skipped++;
                        }
                    }
                    tx.Commit();
                }
            }

            MessageBox.Show(
                "ra_raw ymd 再補正（レースキー基準）\n" +
                string.Format("走査件数={0}, 更新={1}, 変更なし/判定不能={2}\n", scanned, updated, skipped) +
                "※初回のみ自動実行（kv.ymd_fixed_rk=1）",
                "再補正完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ▼Form1.cs 内（private メソッドのままでOK）
        private void EnsureFixYmdOnce(SQLiteConnection conOuter)
        {
            // 念のため：kvが無ければ作る
            using (var c = conOuter.CreateCommand())
            {
                c.CommandText = "CREATE TABLE IF NOT EXISTS kv(key TEXT PRIMARY KEY, val TEXT);";
                c.ExecuteNonQuery();
            }

            EnsureRaRawTable(conOuter);
            bool needLenFix = true;

            using (var cmd = conOuter.CreateCommand())
            {
                // ここを key/val に
                cmd.CommandText = "SELECT val FROM kv WHERE key='ymd_fixed' LIMIT 1;";
                var v = cmd.ExecuteScalar();
                if (v != null && v != DBNull.Value && v.ToString() == "1") needLenFix = false;
            }
            if (!needLenFix) return;

            // ここは元の処理（長さ補正など）
            FixRaRawYmdOnceVerbose();

            using (var cmd = conOuter.CreateCommand())
            {
                // ここも key/val に
                cmd.CommandText = "INSERT OR REPLACE INTO kv(key, val) VALUES('ymd_fixed','1');";
                cmd.ExecuteNonQuery();
            }
        }


        // ====== race スキーマを正規化 =====
        private void EnsureRaceSchemaV1(SQLiteConnection con)

        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='race';";
                bool exists = Convert.ToInt64(cmd.ExecuteScalar()) > 0;
                if (!exists)
                {
                    cmd.CommandText = @"
CREATE TABLE race(
  race_key TEXT PRIMARY KEY,
  ymd      TEXT NOT NULL,
  jyo      TEXT NOT NULL,
  race_no  INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_race_ymd_jyo ON race(ymd, jyo);";
                    cmd.ExecuteNonQuery();
                    return;
                }

                cmd.CommandText = "PRAGMA table_info(race);";
                var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) cols.Add(Convert.ToString(rd["name"]));
                }

                bool ok = cols.Contains("race_key") && cols.Contains("ymd") && cols.Contains("jyo") && cols.Contains("race_no");
                if (ok) return;

                string bak = "race_bak_" + DateTime.Now.ToString("yyyyMMddHHmmss");
                cmd.CommandText = "ALTER TABLE race RENAME TO " + bak + ";";
                cmd.ExecuteNonQuery();

                cmd.CommandText = @"
CREATE TABLE race(
  race_key TEXT PRIMARY KEY,
  ymd      TEXT NOT NULL,
  jyo      TEXT NOT NULL,
  race_no  INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_race_ymd_jyo ON race(ymd, jyo);";
                cmd.ExecuteNonQuery();

                cmd.CommandText = @"
INSERT OR IGNORE INTO race(race_key, ymd, jyo, race_no)
SELECT
  race_key,
  CASE
    WHEN EXISTS(SELECT 1 FROM pragma_table_info('" + bak + @"') WHERE name='date')
         AND date IS NOT NULL AND length(date)=8
      THEN date
    WHEN EXISTS(SELECT 1 FROM pragma_table_info('" + bak + @"') WHERE name='date')
         AND date LIKE '____-__-__'
      THEN replace(date,'-','')
    ELSE substr(race_key,1,8)
  END AS ymd,
  substr(race_key,9,2) AS jyo,
  CAST(substr(race_key,11,2) AS INT) AS race_no
FROM " + bak + @"
WHERE race_key IS NOT NULL;";
                try { cmd.ExecuteNonQuery(); } catch { }
            }
        } // ▼▼▼ ここから追加：RGS/AAS の土台テーブルを作る ▼▼▼
          // ▼▼▼ ここから追加：RGS/AAS の土台テーブルを作る ▼▼▼
        private void EnsureRgsBaseSchema(SQLiteConnection con)
        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS result_min(
  race_key  TEXT NOT NULL,
  horse_no  INTEGER NOT NULL,
  finish    INTEGER,
  pay_win   INTEGER,
  pay_place INTEGER,
  PRIMARY KEY(race_key, horse_no)
);
CREATE INDEX IF NOT EXISTS idx_result_min_race ON result_min(race_key);

CREATE TABLE IF NOT EXISTS odds_min(
  race_key TEXT NOT NULL,
  horse_no INTEGER NOT NULL,
  ts       TEXT NOT NULL,
  win      REAL,
  place    REAL,
  PRIMARY KEY(race_key, horse_no, ts)
);

CREATE TABLE IF NOT EXISTS odds_last(
  race_key TEXT NOT NULL,
  horse_no INTEGER NOT NULL,
  ts       TEXT,
  win      REAL,
  place    REAL,
  PRIMARY KEY(race_key, horse_no)
);

CREATE TABLE IF NOT EXISTS scores(
  entry_key TEXT PRIMARY KEY,
  race_key  TEXT NOT NULL,
  horse_no  INTEGER NOT NULL,
  rgs       REAL,
  aas       REAL,
  ver       TEXT,
  pop_tag   TEXT
);
CREATE INDEX IF NOT EXISTS idx_scores_race ON scores(race_key);

-- ★ 追加：entry_map（Step14相当。無くてもRGSが動くよう常に器を用意）
CREATE TABLE IF NOT EXISTS entry_map(
  entry_key TEXT PRIMARY KEY,
  race_key  TEXT NOT NULL,
  horse_no  INTEGER NOT NULL,
  uma_id    TEXT
);
CREATE UNIQUE INDEX IF NOT EXISTS idx_entry_map_rh ON entry_map(race_key, horse_no);

CREATE TABLE IF NOT EXISTS weight_years(
  year TEXT PRIMARY KEY,
  w    REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS weight_odds(
  bucket TEXT PRIMARY KEY,
  w      REAL NOT NULL
);";
                cmd.ExecuteNonQuery();
            }
        }


        // テーブルが全部できたかを簡易チェック（足りない名前を返す。全部OKなら空文字）
        // テーブルが全部できたかを簡易チェック（足りない名前を返す。全部OKなら空文字）
        private string VerifyRgsBaseSchema(SQLiteConnection con)
        {
            var need = new[] { "result_min", "odds_min", "odds_last", "scores",
                       "weight_years", "weight_odds", "entry_map" }; // ★ entry_map を追加
            var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var c = con.CreateCommand())
            {
                c.CommandText = "SELECT name FROM sqlite_master WHERE type='table';";
                using (var r = c.ExecuteReader())
                    while (r.Read()) have.Add(Convert.ToString(r["name"]));
            }
            var missing = need.Where(t => !have.Contains(t)).ToArray();
            return (missing.Length == 0) ? "" : string.Join(", ", missing);
        }

        // ▲▲▲ ここまで追加 ▲▲▲


        // ================== ボタン群 ==================

        // ============ 開催日→RACE一括 ============
        // ★←ここから貼る（btnOneClickDay_Click 全文差し替え）
        // [MOD] 行単位ログ＋総括ログを追加（要件A）／開催別R数をダイアログで比較表示（要件B）
        private void btnOneClickDay_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            int nRaDay = 0, nHdrNew = 0, nHdrSkip = 0, nRaceIns = 0;

            // [ADD] 総括用カウンタ
            int rowsRead = 0;      // ra_day を読んだ行数
            int keysTotal = 0;     // その日の抽出キー合計

            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureRaRawTable(con);
                    EnsureFixYmdOnce(con);
                    EnsureRaceSchemaV1(con);

                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;

                        // 1) ra_raw → ra_day（対象日だけ）
                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS ra_day(
  id   TEXT PRIMARY KEY,
  ymd  TEXT NOT NULL,
  file TEXT,
  ts   TEXT,
  raw  TEXT NOT NULL
);";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "DELETE FROM ra_day;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
INSERT OR REPLACE INTO ra_day(id, ymd, file, ts, raw)
SELECT id, ymd, file, ts, raw
  FROM ra_raw
 WHERE ymd = @ymd;";
                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@ymd", ymd);
                        nRaDay = cmd.ExecuteNonQuery();

                        cmd.CommandText = "CREATE INDEX IF NOT EXISTS idx_ra_day_ymd ON ra_day(ymd);";
                        cmd.Parameters.Clear();
                        cmd.ExecuteNonQuery();

                        // 2) ra_day → race_hdr（全キー抽出）
                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS race_hdr(
  race_key TEXT PRIMARY KEY,
  ymd      TEXT NOT NULL,
  jyo      TEXT NOT NULL,
  race_no  INTEGER NOT NULL,
  src_id   TEXT,
  file     TEXT,
  ts       TEXT
);";
                        cmd.ExecuteNonQuery();

                        using (var rdCmd = con.CreateCommand())
                        {
                            rdCmd.CommandText = "SELECT id, ymd, file, ts, raw FROM ra_day ORDER BY id;";
                            using (var rd = rdCmd.ExecuteReader())
                            {
                                while (rd.Read())
                                {
                                    rowsRead++;
                                    string id = Convert.ToString(rd["id"]);
                                    string file = Convert.ToString(rd["file"]);
                                    string ts = Convert.ToString(rd["ts"]);
                                    string raw = Convert.ToString(rd["raw"]);

                                    // [ADD] 行頭ログ（要件Aの「行頭ログ」）
                                    Log("[OneClickDay] ra_day row#" + rowsRead +
                                        " id=" + id +
                                        " file=" + (file ?? "") +
                                        " ts=" + (ts ?? ""));

                                    var keys = FindRaceKeysAll(raw, ymd);
                                    int found = keys.Count;
                                    keysTotal += found;

                                    if (found == 0)
                                    {
                                        nHdrSkip++;
                                        // [ADD] keys=0 の場合のログ
                                        Log("[OneClickDay]  -> keys=0 (skip)");
                                        continue;
                                    }

                                    int insThisRow = 0, dupThisRow = 0;

                                    for (int i = 0; i < keys.Count; i++)
                                    {
                                        var k = keys[i];

                                        cmd.CommandText = @"
INSERT OR IGNORE INTO race_hdr(race_key, ymd, jyo, race_no, src_id, file, ts)
VALUES(@rk, @ymd2, @jyo, @no, @id, @file, @ts);";
                                        cmd.Parameters.Clear();
                                        cmd.Parameters.AddWithValue("@rk", k.RaceKey);
                                        cmd.Parameters.AddWithValue("@ymd2", ymd);
                                        cmd.Parameters.AddWithValue("@jyo", k.Jyo);
                                        cmd.Parameters.AddWithValue("@no", k.RaceNo);
                                        cmd.Parameters.AddWithValue("@id", id);
                                        cmd.Parameters.AddWithValue("@file", file ?? "");
                                        cmd.Parameters.AddWithValue("@ts", ts ?? "");
                                        int n = cmd.ExecuteNonQuery();
                                        if (n > 0) { nHdrNew++; insThisRow++; } else { nHdrSkip++; dupThisRow++; }

                                        // race への最低限のひも付け（存在しなければ）
                                        cmd.Parameters.Clear();
                                        cmd.CommandText = @"
INSERT OR IGNORE INTO race(race_key, ymd, jyo, race_no)
VALUES(@rk, @ymd3, @jyo2, @no2);";
                                        cmd.Parameters.AddWithValue("@rk", k.RaceKey);
                                        cmd.Parameters.AddWithValue("@ymd3", ymd);
                                        cmd.Parameters.AddWithValue("@jyo2", k.Jyo);
                                        cmd.Parameters.AddWithValue("@no2", k.RaceNo);
                                        int m = cmd.ExecuteNonQuery();
                                        if (m > 0) nRaceIns++;
                                    }
                                    var preview = (keys.Count > 0)
    ? string.Join(",", keys.Take(3).Select(k => (k.Jyo ?? "??") + "-" + k.RaceNo.ToString("00")).ToArray())
    : "";
                                    Log("[OneClickDay]  -> keys=" + found +
                                        " hdr_new+=" + insThisRow +
                                        " hdr_skip+=" + dupThisRow +
                                        (preview.Length > 0 ? " sample=[" + preview + "]" : ""));
                                }
                            }
                        }

                        tx.Commit();

                        // [ADD] 総括ログ（要件Aの「総括ログ」）
                        Log("[OneClickDaySummary] ymd=" + ymd +
                            " ra_day_rows=" + rowsRead +
                            " keys_total=" + keysTotal +
                            " race_hdr_new_total=" + nHdrNew +
                            " race_hdr_skip_total=" + nHdrSkip +
                            " race_inserted=" + nRaceIns);
                    }

                    // [B] ダイアログ：race_hdr / race の開催別R数を表示（差分は★）
                    var cmp = BuildJyoCompare(con, ymd);
                    var sbHdr = cmp.Item1; // race_hdr
                    var sbRace = cmp.Item2; // race
                    var sbDiff = cmp.Item3; // 比較（★強調）

                    MessageBox.Show(
                        "[開催日→RACE一括 完了]\n" +
                        "対象日: " + ymd + "\n" +
                        string.Format("ra_day 抽出   : {0} 件\n", nRaDay) +
                        string.Format("race_hdr 新規 : {0} 件（既存/スキップ: {1}）\n", nHdrNew, nHdrSkip) +
                        string.Format("race  INSERT  : {0} 件\n\n", nRaceIns) +
                        "[開催別レース数（race_hdr）]\n" + sbHdr.ToString() + "\n" +
                        "[開催別レース数（race）]\n" + sbRace.ToString() + "\n" +
                        "[比較] jyo: hdr vs race（★=差分あり）\n" + sbDiff.ToString(),
                        "開催日→RACE一括", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                Log("[RACE一括] エラー: " + ex); // [MOD] 二段記録
                MessageBox.Show("開催日→RACE一括でエラー: " + ex.Message, "開催日→RACE一括",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ★←ここまで貼る


        // [ADD] jyo別カウント比較（race_hdr / race）
        private Tuple<StringBuilder, StringBuilder, StringBuilder> BuildJyoCompare(SQLiteConnection con, string ymd)
        {
            var hdr = new Dictionary<string, int>();
            var rac = new Dictionary<string, int>();
            using (var c = con.CreateCommand())
            {
                c.CommandText = "SELECT jyo, COUNT(*) FROM race_hdr WHERE ymd=@d GROUP BY jyo ORDER BY jyo;";
                c.Parameters.AddWithValue("@d", ymd);
                using (var r = c.ExecuteReader())
                {
                    while (r.Read()) hdr[Convert.ToString(r[0])] = Convert.ToInt32(r[1]);
                }
            }
            using (var c = con.CreateCommand())
            {
                c.CommandText = "SELECT jyo, COUNT(*) FROM race WHERE ymd=@d GROUP BY jyo ORDER BY jyo;";
                c.Parameters.AddWithValue("@d", ymd);
                using (var r = c.ExecuteReader())
                {
                    while (r.Read()) rac[Convert.ToString(r[0])] = Convert.ToInt32(r[1]);
                }
            }

            var sbHdr = new StringBuilder();
            foreach (var k in hdr.Keys.OrderBy(x => x)) sbHdr.AppendLine("場=" + k + ": " + hdr[k] + "R");

            var sbRace = new StringBuilder();
            foreach (var k in rac.Keys.OrderBy(x => x)) sbRace.AppendLine("場=" + k + ": " + rac[k] + "R");

            var allJ = new SortedSet<string>(hdr.Keys);
            foreach (var k in rac.Keys) allJ.Add(k);

            var sbDiff = new StringBuilder();
            foreach (var j in allJ)
            {
                int a = hdr.ContainsKey(j) ? hdr[j] : 0;
                int b = rac.ContainsKey(j) ? rac[j] : 0;
                string mark = (a != b) ? " ★" : "";
                sbDiff.AppendLine(j + ": " + a + " vs " + b + mark);
            }

            return new Tuple<StringBuilder, StringBuilder, StringBuilder>(sbHdr, sbRace, sbDiff);
        }

        // ====== JVInit テスト ======
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                if (jv == null) jv = new JVLinkClass();
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    var sid = GetSid(con);
                    int rc = jv.JVInit(sid);
                    if (rc != 0) { MessageBox.Show("JVInit失敗 (戻り値=" + rc + ")"); return; }
                }
                MessageBox.Show("JV-Link 初期化成功！");
            }
            catch (Exception ex) { Log("[JVInit] 例外: " + ex); MessageBox.Show("例外: " + ex.Message); } // [MOD]
        }

        private void button2_Click(object sender, EventArgs e) { } // 未使用

        // ====== SQLite 疎通 ======
        private void button2_Click_1(object sender, EventArgs e)
        {
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS ping(ts TEXT);";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "INSERT INTO ping(ts) VALUES (@ts);";
                        cmd.Parameters.AddWithValue("@ts", DateTime.Now.ToString("s"));
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "SELECT COUNT(*) FROM ping;";
                        var n = Convert.ToInt32(cmd.ExecuteScalar());
                        MessageBox.Show("SQLite疎通OK / ping件数=" + n + "\nDB: " + GetDbPath());
                    }
                }
            }
            catch (Exception ex) { Log("[DBテスト] 失敗: " + ex); MessageBox.Show("DBテスト失敗: " + ex.Message); } // [MOD]
        }

        // ====== スキーマ作成 ======
        private void btnCreateSchema_Click(object sender, EventArgs e)
        {
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
PRAGMA journal_mode=WAL;
PRAGMA synchronous=NORMAL;

CREATE TABLE IF NOT EXISTS race (
  race_key TEXT PRIMARY KEY,
  ymd      TEXT, jyo TEXT, race_no INTEGER
);
CREATE TABLE IF NOT EXISTS entry (
  race_key TEXT, horse_id TEXT,
  frame INTEGER, number INTEGER,
  PRIMARY KEY (race_key, horse_id)
);
CREATE TABLE IF NOT EXISTS result (
  race_key TEXT, horse_id TEXT,
  finish INTEGER,
  PRIMARY KEY (race_key, horse_id)
);
CREATE TABLE IF NOT EXISTS odds_rt (
  race_key TEXT, horse_id TEXT, ts TEXT,
  win REAL, place REAL,
  PRIMARY KEY (race_key, horse_id, ts)
);
CREATE INDEX IF NOT EXISTS idx_race_ymd_jyo ON race(ymd, jyo);";
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("スキーマ作成完了：\n" + GetDbPath());
            }
            catch (Exception ex) { Log("[スキーマ作成] 失敗: " + ex); MessageBox.Show("スキーマ作成失敗: " + ex.Message); } // [MOD]
        }

        // ====== 設定初期化 ======
        private void btnInitApp_Click(object sender, EventArgs e)
        {
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS kv ( key TEXT PRIMARY KEY, val TEXT );
CREATE TABLE IF NOT EXISTS ingest_log (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  at TEXT, job TEXT, note TEXT
);
INSERT OR IGNORE INTO kv(key, val) VALUES
  ('last_race_fromtime', '00000000000000'),
  ('last_odds_rt_ts',    ''),
  ('sid',                '" + DefaultSid + @"');";
                        cmd.ExecuteNonQuery();
                        tx.Commit();
                    }
                }
                MessageBox.Show("設定初期化OK：\n" + GetDbPath());
            }
            catch (Exception ex) { Log("[設定初期化] エラー: " + ex); MessageBox.Show("設定初期化エラー: " + ex.Message); } // [MOD]
        }

        private void btnCountRaces_Click(object sender, EventArgs e) { } // 未使用

        // ====== RA保存（当日1日分） ======
        private class Attempt
        {
            public string FromTime;
            public int Opt;
            public string Label;
            public Attempt(string f, int o, string l) { FromTime = f; Opt = o; Label = l; }
        }

        // ★←ここに貼る（btnSaveRA_Click 全文置き換え）
        // [MOD] フリーズ対策：再入ガード・DoEvents・時間/件数リミット・Open前に必ずClose・エラーヒント
        // [MOD v2] RA保存（当日1日分）：Option=1優先 + Option=3(セットアップ)フォールバック、当日判定を強化
        // ★ RA保存（当日1日分）：不足時はセットアップ(Opt=3)→今週(Opt=2)で再取得
        private void btnSaveRA_Click(object sender, EventArgs e)
        {
            if (System.Threading.Interlocked.Exchange(ref _isSavingRA, 1) == 1)
            {
                MessageBox.Show("処理中です。完了をお待ちください。");
                return;
            }

            string ymdTarget = GetTargetYmd();
            const int maxSeconds = 90;       // 1回の読み取り時間上限
            const int maxRaRead = 400000;   // 安全上限
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int lastPump = Environment.TickCount;
            var oldText = this.Text;
            this.UseWaitCursor = true;

            // 総合カウンタ（複数パス合算）
            int totalInserted = 0, totalReplaced = 0, totalSeen = 0, totalSkipNonTarget = 0, totalRead = 0;
            var perYmd = new Dictionary<string, int>(StringComparer.Ordinal);
            var perFile = new Dictionary<string, int>(StringComparer.Ordinal);
            string lastFileTsForKv = "";

            // 1回分の取得処理（JVOpen〜JVRead〜DB保存）をローカル関数に
            int ReadPass(string fromTime, int opt, string label)
            {
                int readCount = 0, downloadCount = 0;
                string lastFileTs = "";
                SafeJVClose(jv);
                Thread.Sleep(60);

                int rcOpen = jv.JVOpen("RACE", fromTime, opt, ref readCount, ref downloadCount, out lastFileTs);
                Log($"[RA保存] OPEN {label} rc={rcOpen} from={fromTime} opt={opt} readCount={readCount} dl={downloadCount} lastTs={lastFileTs}");
                if (rcOpen != 0) return rcOpen;

                try
                {
                    using (var con = new SQLiteConnection(GetConnString()))
                    {
                        con.Open();
                        using (var tx = con.BeginTransaction())
                        using (var cmd = con.CreateCommand())
                        {
                            cmd.Transaction = tx;

                            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS ra_raw(
  id   TEXT PRIMARY KEY,
  ymd  TEXT NOT NULL,
  file TEXT,
  ts   TEXT,
  raw  TEXT NOT NULL
);";
                            cmd.ExecuteNonQuery();

                            cmd.CommandText = @"INSERT OR REPLACE INTO ra_raw(id, ymd, file, ts, raw)
                                        VALUES(@id, @ymd, @file, @ts, @raw);";
                            var pId = cmd.CreateParameter(); pId.ParameterName = "@id"; cmd.Parameters.Add(pId);
                            var pY = cmd.CreateParameter(); pY.ParameterName = "@ymd"; cmd.Parameters.Add(pY);
                            var pF = cmd.CreateParameter(); pF.ParameterName = "@file"; cmd.Parameters.Add(pF);
                            var pT = cmd.CreateParameter(); pT.ParameterName = "@ts"; cmd.Parameters.Add(pT);
                            var pR = cmd.CreateParameter(); pR.ParameterName = "@raw"; cmd.Parameters.Add(pR);

                            int buffSize = 120000; string buff, filename;
                            var passStart = System.Diagnostics.Stopwatch.StartNew();

                            while (true)
                            {
                                if (passStart.Elapsed.TotalSeconds >= maxSeconds) { Log($"[RA保存] {label} timeout"); break; }
                                if (totalRead >= maxRaRead) { Log($"[RA保存] read limit hit"); break; }

                                int rcRead = jv.JVRead(out buff, out buffSize, out filename);
                                if (rcRead == 0) break;       // 終端
                                if (rcRead == -1) continue;   // 付随情報
                                if (rcRead == -3)
                                {           // ダウンロード待ち
                                    Thread.Sleep(120);
                                    if (Environment.TickCount - lastPump > 120)
                                    {
                                        this.Text = $"RA保存 読取待ち… {totalRead:N0}件";
                                        Application.DoEvents();
                                        lastPump = Environment.TickCount;
                                    }
                                    continue;
                                }
                                if (rcRead < 0)
                                {
                                    tx.Rollback();
                                    SafeJVClose(jv);
                                    MessageBox.Show("JVReadエラー: " + rcRead + " (" + filename + ")");
                                    return rcRead;
                                }

                                if (!buff.StartsWith("RA")) continue;
                                totalRead++;

                                // ===== 差し替え START: 当日判定 & 保存日付の決定 =====

                                // まず「当日の race_key が拾えるか」を優先（YYYYMMDD + JJ + RR または MMDDJJRR）。
                                string rk, jyo; int rno;
                                bool hasKey = TryExtractRaceKey(buff, ymdTarget, out rk, out jyo, out rno);

                                // 受け入れ条件：①当日の race_key がある ②filename に当日8桁がある ③本文に当日8桁がある
                                bool accept =
                                    hasKey
                                    || (!string.IsNullOrEmpty(filename) && filename.IndexOf(ymdTarget, StringComparison.Ordinal) >= 0)
                                    || (buff.IndexOf(ymdTarget, StringComparison.Ordinal) >= 0);

                                if (!accept)
                                {
                                    totalSkipNonTarget++;
                                    continue;
                                }

                                // ★ここがポイント：保存する ymd は必ず「対象日」に固定する★
                                // （作成年月日側に吸い込まれるのを防ぐ）
                                string ymdToUse = ymdTarget;

                                // 画面出力用の集計
                                if (!perYmd.TryGetValue(ymdToUse, out int cntY)) cntY = 0;
                                perYmd[ymdToUse] = cntY + 1;

                                if (!string.IsNullOrEmpty(filename))
                                {
                                    if (!perFile.TryGetValue(filename, out int c)) c = 0;
                                    perFile[filename] = c + 1;
                                }




                                // 保存
                                string id = Sha1Hex(buff);
                                pId.Value = id; pY.Value = ymdToUse; pF.Value = filename ?? "";
                                pT.Value = string.IsNullOrEmpty(lastFileTs) ? DateTime.Now.ToString("yyyyMMddHHmmss") : lastFileTs;
                                pR.Value = buff;

                                using (var chk = con.CreateCommand())
                                {
                                    chk.CommandText = "SELECT 1 FROM ra_raw WHERE id=@id LIMIT 1;";
                                    chk.Parameters.AddWithValue("@id", id);
                                    bool exists = chk.ExecuteScalar() != null;
                                    cmd.ExecuteNonQuery();
                                    if (exists) totalReplaced++; else totalInserted++;
                                }

                                if (ymdToUse == ymdTarget) totalSeen++;

                                if ((totalRead % 100) == 0 || Environment.TickCount - lastPump > 120)
                                {
                                    this.Text = $"RA保存 {label} 読取{totalRead:N0}件 / 当日ヒット{totalSeen:N0}件";
                                    Application.DoEvents();
                                    lastPump = Environment.TickCount;
                                }
                            } // while

                            tx.Commit();
                            lastFileTsForKv = string.IsNullOrEmpty(lastFileTsForKv) ? lastFileTs : lastFileTsForKv;
                        } // using cmd
                    } // using con
                }
                finally
                {
                    SafeJVClose(jv);
                }
                return 0;
            } // ReadPass

            try
            {
                // JVInit
                using (var con0 = new SQLiteConnection(GetConnString()))
                {
                    con0.Open();
                    EnsureCreateRaRawTable(con0);
                    EnsureRaRawTable(con0);
                    EnsureFixYmdOnce(con0);
                    string sid = GetSid(con0);
                    if (jv == null) jv = new JVLinkClass();
                    SafeJVClose(jv);
                    int rcInit = jv.JVInit(sid);
                    if (rcInit != 0) { MessageBox.Show("JVInit失敗: " + rcInit); return; }
                }

                Log("[RA保存(当日)] start ymd=" + ymdTarget);

                // === 1巡目：通常（Opt=1） ===
                string dayFrom = ymdTarget + "000000";
                ReadPass(dayFrom, 1, "day+opt1");

                // === 不足チェック → 取り直し ===
                // 例：12頭×3R ≒ 36件しか見えない等、200件未満なら不足と判定
                if (totalSeen < 200)
                {
                    string monthHead = ymdTarget.Substring(0, 6) + "01000000";
                    Log("[RA保存(当日)] 少なすぎ → セットアップ(Opt=3)で再取得");
                    ReadPass(monthHead, 3, "month-head+opt3");

                    if (totalSeen < 200)
                    {
                        Log("[RA保存(当日)] まだ少ない → 週次(Opt=2)でも再取得");
                        ReadPass(dayFrom, 2, "day+opt2");
                    }
                }

                // === 末尾：kv に lastFileTimestamp を保存（次回差分用） ===
                try
                {
                    using (var conKv = new SQLiteConnection(GetConnString()))
                    {
                        conKv.Open();
                        EnsureKv(conKv);
                        using (var cmdKv = conKv.CreateCommand())
                        {
                            cmdKv.CommandText = "INSERT OR REPLACE INTO kv(key, val) VALUES('last_race_fromtime', @v);";
                            cmdKv.Parameters.AddWithValue("@v", string.IsNullOrEmpty(lastFileTsForKv) ? "00000000000000" : lastFileTsForKv);
                            cmdKv.ExecuteNonQuery();
                        }
                    }
                }
                catch { /* 無視 */ }

                // 画面用まとめ
                string topYmd = perYmd.Count == 0 ? "(なし)" :
                    string.Join("\n", perYmd.OrderByDescending(k => k.Key).Take(10).Select(kv => kv.Key + ": " + kv.Value + "件"));

                string topFiles = perFile.Count == 0 ? "(なし)" :
                    string.Join("\n", perFile.OrderByDescending(x => x.Value).Take(5).Select(x => $"{x.Key}: {x.Value}件"));

                MessageBox.Show(
                    "RA保存（当日1日分・RAW）完了\n" +
                    $"target={ymdTarget}\n" +
                    $"RA総件数(読取)={totalRead}\n" +
                    $"対象日ヒット(seen)={totalSeen} / 新規={totalInserted} / 置換={totalReplaced} / 当日外スキップ={totalSkipNonTarget}\n" +
                    "DB=" + GetDbPath() + "\n" +
                    "--- 検出した施行日(上位) ---\n" + topYmd + "\n\n" +
                    "--- filename別 上位5 ---\n" + topFiles
                );

                Log($"[RA保存(当日)] done read={totalRead} hit={totalSeen} ins={totalInserted} rep={totalReplaced} skip={totalSkipNonTarget} sec={sw.Elapsed.TotalSeconds:F1}");
            }
            catch (Exception ex)
            {
                Log("[RA保存(当日)] 例外: " + ex);
                MessageBox.Show("RA保存(当日)でエラー: " + ex.Message);
            }
            finally
            {
                this.Text = oldText;
                this.UseWaitCursor = false;
                System.Threading.Interlocked.Exchange(ref _isSavingRA, 0);
            }
        }




        // ====== RA保存（検出日すべて：期間限定） ======
        private void btnSaveRAAll_Click(object sender, EventArgs e)
        {
            int daysBack = 90;
            string ymdFrom = DateTime.Today.AddDays(-daysBack).ToString("yyyyMMdd");
            string fromTime = ymdFrom + "000000";

            int maxSeconds = 90;
            int maxRa = 200000;
            var sw = System.Diagnostics.Stopwatch.StartNew();

            using (var con0 = new SQLiteConnection(GetConnString()))
            {
                con0.Open();
                EnsureRaRawTable(con0);
                EnsureCreateRaRawTable(con0);
                EnsureFixYmdOnce(con0);
                string sid = GetSid(con0);

                if (jv == null) jv = new JVLinkClass();
                int rcInit = jv.JVInit(sid);
                if (rcInit != 0) { MessageBox.Show("JVInit失敗: " + rcInit); return; }

                var attempts = new List<Attempt>();
                attempts.Add(new Attempt(fromTime, 2, "range+opt2")); // 先に“今週”を落とす
                attempts.Add(new Attempt(fromTime, 1, "range+opt1"));

                int readCount = 0, downloadCount = 0, rcOpen = -1;
                string lastFileTs = "", useFrom = "", useLabel = ""; int useOpt = 0;

                for (int ai = 0; ai < attempts.Count; ai++)
                {
                    var a = attempts[ai];
                    readCount = 0; downloadCount = 0; lastFileTs = "";
                    rcOpen = jv.JVOpen("RACE", a.FromTime, a.Opt,
                                       ref readCount, ref downloadCount, out lastFileTs);
                    if (rcOpen == 0) { useFrom = a.FromTime; useOpt = a.Opt; useLabel = a.Label; break; }
                }
                if (rcOpen != 0) { MessageBox.Show("JVOpen失敗: rc=" + rcOpen); return; }

                int inserted = 0, replaced = 0, raAny = 0;
                var perYmd = new Dictionary<string, int>();

                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS ra_raw(
  id   TEXT PRIMARY KEY,
  ymd  TEXT NOT NULL,
  file TEXT,
  ts   TEXT,
  raw  TEXT NOT NULL
);";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"INSERT OR REPLACE INTO ra_raw(id, ymd, file, ts, raw)
                                            VALUES(@id, @ymd, @file, @ts, @raw);";
                        var pId = cmd.CreateParameter(); pId.ParameterName = "@id"; cmd.Parameters.Add(pId);
                        var pY = cmd.CreateParameter(); pY.ParameterName = "@ymd"; cmd.Parameters.Add(pY);
                        var pF = cmd.CreateParameter(); pF.ParameterName = "@file"; cmd.Parameters.Add(pF);
                        var pT = cmd.CreateParameter(); pT.ParameterName = "@ts"; cmd.Parameters.Add(pT);
                        var pR = cmd.CreateParameter(); pR.ParameterName = "@raw"; cmd.Parameters.Add(pR);

                        int buffSize = 110000; string buff, filename;

                        try
                        {
                            while (true)
                            {
                                if (sw.Elapsed.TotalSeconds >= maxSeconds || raAny >= maxRa) break;

                                int rcRead = jv.JVRead(out buff, out buffSize, out filename);
                                if (rcRead == 0) break;
                                if (rcRead == -1) continue;
                                if (rcRead == -3) { Thread.Sleep(100); continue; }
                                if (rcRead < 0) { MessageBox.Show("JVReadエラー: " + rcRead + " (" + filename + ")"); tx.Rollback(); jv.JVClose(); return; }

                                if (!buff.StartsWith("RA")) continue;
                                raAny++;

                                string recYmd;
                                if (!TryGetYmdViaRaceKeyScan(buff, out recYmd) && !TryGetRaYmd(buff, out recYmd)) continue;

                                int cnt;
                                if (!perYmd.TryGetValue(recYmd, out cnt)) cnt = 0;
                                perYmd[recYmd] = cnt + 1;

                                string id = Sha1Hex(buff);
                                pId.Value = id; pY.Value = recYmd; pF.Value = filename ?? "";
                                pT.Value = string.IsNullOrEmpty(lastFileTs) ? DateTime.Now.ToString("yyyyMMddHHmmss") : lastFileTs;
                                pR.Value = buff;

                                using (var chk = con.CreateCommand())
                                {
                                    chk.CommandText = "SELECT 1 FROM ra_raw WHERE id=@id LIMIT 1;";
                                    chk.Parameters.AddWithValue("@id", id);
                                    bool exists = chk.ExecuteScalar() != null;
                                    cmd.ExecuteNonQuery();
                                    if (exists) replaced++; else inserted++;
                                }

                                this.Text = "RA保存(範囲:" + ymdFrom + "～今日) 読取:" + raAny.ToString("N0") +
                                            "  INS:" + inserted.ToString("N0") +
                                            "/REP:" + replaced.ToString("N0") +
                                            "  経過:" + ((int)sw.Elapsed.TotalSeconds) + "s";
                                Application.DoEvents();
                            }
                        }
                        finally { jv.JVClose(); }

                        tx.Commit();
                    }
                }

                sw.Stop();
                string top = "(なし)";
                if (perYmd.Count > 0)
                {
                    var lines = new List<string>();
                    foreach (var kv in perYmd.OrderByDescending(k => k.Key).Take(10))
                        lines.Add(kv.Key + ": " + kv.Value + "件");
                    top = string.Join("\n", lines.ToArray());
                }

                MessageBox.Show(
                    "RA保存（検出日すべて：期間限定）完了\n" +
                    "open from=" + useFrom + " (label=" + useLabel + ") option=" + useOpt + "\n" +
                    "対象期間: " + ymdFrom + " ～ 今日\n" +
                    "RA総件数(読取)=" + raAny.ToString("N0") + "\n" +
                    "INSERT=" + inserted.ToString("N0") + " / REPLACE=" + replaced.ToString("N0") + "\n" +
                    "実行時間=" + sw.Elapsed.TotalSeconds.ToString("F1") + "s\n" +
                    "DB=" + GetDbPath() + "\n" +
                    "--- 検出した施行日（上位10） ---\n" + top
                );

                this.Text = "Form1";
            }
        }

        // ====== ra_raw 集計 ======
        private void btnCountRaRaw_Click(object sender, EventArgs e)
        {
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM ra_raw;";
                        var total = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);

                        cmd.CommandText = @"
SELECT ymd, COUNT(*) AS cnt
  FROM ra_raw
 GROUP BY ymd
 ORDER BY ymd DESC
 LIMIT 20;";
                        var sb = new StringBuilder();
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                                sb.AppendLine(rd["ymd"] + ": " + rd["cnt"] + "件");
                        }

                        MessageBox.Show("ra_raw 総件数=" + total + "件\nDB=" + GetDbPath() + "\n--- 最近の日付別 ---\n" + sb);
                    }
                }
            }
            catch (Exception ex) { Log("[ra_raw集計] 失敗: " + ex); MessageBox.Show("集計失敗: " + ex.Message); } // [MOD]
        }

        // ====== ra_day 抽出 ======
        private void btnTest_Click(object sender, EventArgs e)
        {
            string ymdTarget = GetTargetYmd();

            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureRaRawTable(con);
                    EnsureFixYmdOnce(con);

                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;

                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS ra_day(
  id   TEXT PRIMARY KEY,
  ymd  TEXT NOT NULL,
  file TEXT,
  ts   TEXT,
  raw  TEXT NOT NULL
);";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "DELETE FROM ra_day;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
INSERT OR REPLACE INTO ra_day(id, ymd, file, ts, raw)
SELECT id, ymd, file, ts, raw
  FROM ra_raw
 WHERE ymd = @ymd;";
                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@ymd", ymdTarget);
                        int n = cmd.ExecuteNonQuery();

                        cmd.CommandText = "CREATE INDEX IF NOT EXISTS idx_ra_day_ymd ON ra_day(ymd);";
                        cmd.Parameters.Clear();
                        cmd.ExecuteNonQuery();

                        tx.Commit();

                        cmd.CommandText = @"
SELECT substr(raw,1,100) AS head
  FROM ra_day
 ORDER BY id
 LIMIT 5;";
                        var sb = new StringBuilder();
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read()) sb.AppendLine(Convert.ToString(rd["head"]));
                        }

                        MessageBox.Show(
                            "ra_day 抽出完了\n" +
                            "対象日=" + ymdTarget + "\n" +
                            "抽出件数=" + n + "\n" +
                            "DB=" + GetDbPath() + "\n" +
                            "--- 先頭プレビュー(最大5行) ---\n" + sb.ToString()
                        );
                    }
                }
            }
            catch (Exception ex) { Log("[ra_day抽出] エラー: " + ex); MessageBox.Show("抽出エラー: " + ex.Message); } // [MOD]
        }

        // ====== race_hdr 作成（全キー抽出版） ======
        private void btnMakeRaceHdr_Click(object sender, EventArgs e)
        {
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();

                    int total = 0, made = 0, skipped = 0;
                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;

                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS race_hdr(
  race_key TEXT PRIMARY KEY,
  ymd      TEXT NOT NULL,
  jyo      TEXT NOT NULL,
  race_no  INTEGER NOT NULL,
  src_id   TEXT,
  file     TEXT,
  ts       TEXT
);";
                        cmd.ExecuteNonQuery();

                        using (var rdCmd = con.CreateCommand())
                        {
                            rdCmd.CommandText = "SELECT id, ymd, file, ts, raw FROM ra_day ORDER BY id;";
                            using (var rd = rdCmd.ExecuteReader())
                            {
                                while (rd.Read())
                                {
                                    total++;
                                    string id = Convert.ToString(rd["id"]);
                                    string ymd = Convert.ToString(rd["ymd"]);
                                    string file = Convert.ToString(rd["file"]);
                                    string ts = Convert.ToString(rd["ts"]);
                                    string raw = Convert.ToString(rd["raw"]);

                                    var keys = FindRaceKeysAll(raw, ymd, file);
                                    if (keys.Count == 0) { skipped++; continue; }

                                    for (int i = 0; i < keys.Count; i++)
                                    {
                                        var k = keys[i];
                                        cmd.CommandText = @"
INSERT OR IGNORE INTO race_hdr(race_key, ymd, jyo, race_no, src_id, file, ts)
VALUES(@rk, @ymd, @jyo, @no, @id, @file, @ts);";
                                        cmd.Parameters.Clear();
                                        cmd.Parameters.AddWithValue("@rk", k.RaceKey);
                                        cmd.Parameters.AddWithValue("@ymd", ymd);
                                        cmd.Parameters.AddWithValue("@jyo", k.Jyo);
                                        cmd.Parameters.AddWithValue("@no", k.RaceNo);
                                        cmd.Parameters.AddWithValue("@id", id);
                                        cmd.Parameters.AddWithValue("@file", file ?? "");
                                        cmd.Parameters.AddWithValue("@ts", ts ?? "");
                                        made += cmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }

                        cmd.CommandText = "CREATE INDEX IF NOT EXISTS idx_race_hdr_ymd_jyo ON race_hdr(ymd, jyo);";
                        cmd.Parameters.Clear();
                        cmd.ExecuteNonQuery();

                        tx.Commit();
                    }

                    int cntHdr = 0;
                    using (var c2 = con.CreateCommand())
                    {
                        c2.CommandText = "SELECT COUNT(*) FROM race_hdr;";
                        cntHdr = Convert.ToInt32(c2.ExecuteScalar());

                        c2.CommandText = @"
SELECT ymd, jyo, COUNT(*) AS races
  FROM race_hdr
 GROUP BY ymd, jyo
 ORDER BY ymd DESC, jyo
 LIMIT 10;";
                        var sb = new StringBuilder();
                        using (var r2 = c2.ExecuteReader())
                        {
                            while (r2.Read())
                                sb.AppendLine(r2["ymd"] + "-" + r2["jyo"] + ": " + r2["races"] + "R");
                        }

                        MessageBox.Show(
                            "race_hdr 作成完了\n" +
                            "読込=" + total + "件 / 新規=" + made + "件 / スキップ=" + skipped + "件\n" +
                            "race_hdr総数=" + cntHdr + "件\n" +
                            "DB=" + GetDbPath() + "\n" +
                            "--- 最近10件の開催別レース数 ---\n" + sb.ToString()
                        );
                    }
                }
            }
            catch (Exception ex) { Log("[race_hdr作成] エラー: " + ex); MessageBox.Show("race_hdr 作成エラー: " + ex.Message); } // [MOD]
        }

        // ====== RACE登録（差分INSERT） ======
        private void btnUpsertRace_Click(object sender, EventArgs e)
        {
            var cs = GetConnString();
            try
            {
                using (var con = new SQLiteConnection(cs))
                {
                    con.Open();
                    EnsureRaceSchemaV1(con);

                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;

                        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='race_hdr';";
                        if (cmd.ExecuteScalar() == null)
                        {
                            MessageBox.Show("race_hdr が見つかりません。\n先に「RACE件数（ヘッダ生成）」を実行してください。", "RACE登録",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        cmd.CommandText = "SELECT COUNT(*) FROM race_hdr;"; long hdrCount = Convert.ToInt64(cmd.ExecuteScalar());
                        cmd.CommandText = "SELECT COUNT(*) FROM race;"; long beforeCount = Convert.ToInt64(cmd.ExecuteScalar());

                        cmd.CommandText = @"
INSERT OR IGNORE INTO race(race_key, ymd, jyo, race_no)
SELECT h.race_key, h.ymd, h.jyo, h.race_no
FROM race_hdr h
WHERE h.race_key IS NOT NULL AND LENGTH(h.race_key) >= 12;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "SELECT COUNT(*) FROM race;"; long afterCount = Convert.ToInt64(cmd.ExecuteScalar());
                        long inserted = afterCount - beforeCount;

                        cmd.CommandText = @"SELECT COUNT(*) FROM race_hdr h JOIN race r ON r.race_key = h.race_key;";
                        long existedNow = Convert.ToInt64(cmd.ExecuteScalar());
                        long skipped = Math.Max(0, existedNow - inserted);

                        tx.Commit();

                        var sb = new StringBuilder();
                        using (var c2 = con.CreateCommand())
                        {
                            c2.CommandText = @"
SELECT ymd, jyo, COUNT(*) AS cnt
FROM race
GROUP BY ymd, jyo
ORDER BY ymd DESC, jyo ASC
LIMIT 30;";
                            using (var rd = c2.ExecuteReader())
                                while (rd.Read()) sb.AppendLine(rd["ymd"] + "  " + rd["jyo"] + "  " + rd["cnt"]);
                        }

                        MessageBox.Show(
                            "[RACE登録 完了]\n" +
                            "race_hdr 総数 : " + hdrCount.ToString("N0") + "\n" +
                            "新規 INSERT   : " + inserted.ToString("N0") + "\n" +
                            "既存スキップ : " + skipped.ToString("N0") + "\n\n" +
                            "[簡易集計] ymd  jyo  レース数（上位30）\n" + sb.ToString(),
                            "RACE登録", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[RACE登録] エラー: " + ex); // [MOD]
                MessageBox.Show("RACE登録でエラー: " + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ====== 診断 ======
        private void btnDiagnose_Click(object sender, EventArgs e)
        {
            string ymdTarget = GetTargetYmd();

            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureFixYmdOnce(con);

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM ra_raw WHERE ymd=@ymd;";
                        cmd.Parameters.AddWithValue("@ymd", ymdTarget);
                        int rawCnt = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);

                        cmd.Parameters.Clear();
                        cmd.CommandText = "SELECT COUNT(*) FROM ra_day WHERE ymd=@ymd;";
                        cmd.Parameters.AddWithValue("@ymd", ymdTarget);
                        int dayCnt = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);

                        cmd.Parameters.Clear();
                        cmd.CommandText = "SELECT COUNT(*) FROM race_hdr WHERE ymd=@ymd;";
                        cmd.Parameters.AddWithValue("@ymd", ymdTarget);
                        int hdrCnt = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);

                        cmd.Parameters.Clear();
                        cmd.CommandText = @"
SELECT jyo, COUNT(*) AS cnt
  FROM race_hdr
 WHERE ymd=@ymd
 GROUP BY jyo
 ORDER BY jyo;";
                        cmd.Parameters.AddWithValue("@ymd", ymdTarget);
                        var perJyo = new StringBuilder();
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                                perJyo.AppendLine(rd["jyo"] + ": " + rd["cnt"] + "R");
                        }

                        cmd.Parameters.Clear();
                        cmd.CommandText = @"
SELECT ymd, COUNT(*) AS cnt
  FROM ra_raw
 GROUP BY ymd
 ORDER BY ymd DESC
 LIMIT 10;";
                        var cand = new StringBuilder();
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                                cand.AppendLine(rd["ymd"] + ": " + rd["cnt"] + "件");
                        }

                        string next;
                        if (rawCnt == 0)
                            next = "→ 「RA保存(当日)」または「RA保存(検出日すべて)」で当日のRAを ra_raw に取得してください。";
                        else if (dayCnt == 0)
                            next = "→ 「ra_day抽出」を押して、対象日を ra_day にコピーしてください。";
                        else if (hdrCnt == 0)
                            next = "→ 「RACE件数（ヘッダ生成）」を押して race_hdr を作成してください。";
                        else
                            next = "→ すでに race_hdr まで作成済みです（同日で再実行すると新規=0で正常）。";

                        MessageBox.Show(
                            "診断結果（対象日 " + ymdTarget + "）\n" +
                            "ra_raw=" + rawCnt + "件 / ra_day=" + dayCnt + "件 / race_hdr=" + hdrCnt + "件\n" +
                            (perJyo.Length > 0 ? "--- 開催別のR数（race_hdr）---\n" + perJyo.ToString() : "") +
                            "\n次の操作: " + next +
                            "\n\nDB: " + GetDbPath() + "\n" +
                            "（候補日：ra_raw 直近10日）\n" + cand.ToString()
                        );
                    }
                }
            }
            catch (Exception ex) { Log("[診断] エラー: " + ex); MessageBox.Show("診断エラー: " + ex.Message); } // [MOD]
        }

        // ====== UI診断 ======
        private void btnCheckUI_Click(object sender, EventArgs e)
        {
            var required = new (string Name, string Text, string Handler)[]
            {
                ("btnInitApp",     "設定初期化",                "btnInitApp_Click"),
                ("btnJVInit",      "JVInit テスト",            "button1_Click"),
                ("btnDbTest",      "DBテスト",                  "button2_Click_1"),
                ("btnSaveRA",      "RA保存(当日)",              "btnSaveRA_Click"),
                ("btnSaveRAAll",   "RA保存(検出日すべて)",      "btnSaveRAAll_Click"),
                ("btnRaDay",       "ra_day抽出",                "btnTest_Click"),
                ("btnMakeRaceHdr", "RACE件数（ヘッダ生成）",    "btnMakeRaceHdr_Click"),
                ("btnUpsertRace",  "RACE登録",                  "btnUpsertRace_Click"),
                ("btnDiagnose",    "診断(対象日)",              "btnDiagnose_Click"),
                ("btnCountRaRaw",  "ra_raw件数（集計）",        "btnCountRaRaw_Click"),
                ("btnCreateSchema","スキーマ作成",              "btnCreateSchema_Click"),
                ("btnCreatePhaseB", "RGS土台作成", "btnCreatePhaseB_Click"),
                ("btnCalcRGS",    "RGS計算",                 "btnCalcRGS_Click"),


            };

            var ok = new List<string>();
            var ng = new List<string>();
            for (int i = 0; i < required.Length; i++)
            {
                var r = required[i];
                var found = FindByNameDeep(this, r.Name) as Button;
                if (found != null) ok.Add(r.Name + "（Text='" + found.Text + "' / Click=" + r.Handler + "）");
                else ng.Add(r.Name + "（推奨Text='" + r.Text + "' / Click=" + r.Handler + "）");
            }

            var msg = new StringBuilder();
            msg.AppendLine("[UI診断] 必須ボタンの有無");
            msg.AppendLine("OK : " + ok.Count + " 件 / NG : " + ng.Count + " 件");
            if (ok.Count > 0) { msg.AppendLine("\n-- 見つかったボタン --"); for (int i = 0; i < ok.Count; i++) msg.AppendLine("  " + ok[i]); }
            if (ng.Count > 0) { msg.AppendLine("\n-- 足りないボタン --"); for (int i = 0; i < ng.Count; i++) msg.AppendLine("  " + ng[i]); }
            MessageBox.Show(msg.ToString(), "UI診断", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private Control FindByNameDeep(Control root, string name)
        {
            foreach (Control c in root.Controls)
            {
                if (c.Name == name) return c;
                var hit = FindByNameDeep(c, name);
                if (hit != null) return hit;
            }
            return null;
        }

        // ====== RGS/AAS 土台 ======
        private void btnCreatePhaseB_Click(object sender, EventArgs e)
        {
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();

                    // 1) テーブルを必ず作る
                    EnsureRgsBaseSchema(con);

                    // 2) 初期データ（重複INSERT防止：空のときだけ）
                    int addYears = 0, addOdds = 0;
                    using (var cmd = con.CreateCommand())
                    {
                        // year の初期投入（直近10年を1.0で）
                        cmd.CommandText = "SELECT COUNT(*) FROM weight_years;";
                        var ny = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                        if (ny == 0)
                        {
                            int yTo = DateTime.Today.Year;
                            int yFrom = yTo - 9;
                            for (int y = yFrom; y <= yTo; y++)
                            {
                                cmd.CommandText = "INSERT OR IGNORE INTO weight_years(year, w) VALUES(@y, 1.0);";
                                cmd.Parameters.Clear();
                                cmd.Parameters.AddWithValue("@y", y.ToString());
                                addYears += cmd.ExecuteNonQuery();
                            }
                        }

                        // odds の初期投入（代表的なバケットを1.0で）
                        cmd.CommandText = "SELECT COUNT(*) FROM weight_odds;";
                        var no = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                        if (no == 0)
                        {
                            string[] buckets = {
                        "1.0-1.9","2.0-2.9","3.0-4.9","5.0-7.9",
                        "8.0-11.9","12.0-19.9","20.0-29.9","30.0-49.9",
                        "50.0-79.9","80.0-99.9","100.0+"
                    };
                            foreach (var b in buckets)
                            {
                                cmd.CommandText = "INSERT OR IGNORE INTO weight_odds(bucket, w) VALUES(@b, 1.0);";
                                cmd.Parameters.Clear();
                                cmd.Parameters.AddWithValue("@b", b);
                                addOdds += cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    // 3) できているか最終チェック
                    string missing = VerifyRgsBaseSchema(con);

                    // 4) 結果表示
                    using (var c2 = con.CreateCommand())
                    {
                        c2.CommandText = "SELECT COUNT(*) FROM weight_years;";
                        var ny = Convert.ToInt32(c2.ExecuteScalar() ?? 0);
                        c2.CommandText = "SELECT COUNT(*) FROM weight_odds;";
                        var no = Convert.ToInt32(c2.ExecuteScalar() ?? 0);

                        MessageBox.Show(
                            "RGS/AAS 土台の作成が完了しました。\n\n" +
                            "[新規投入]\n" +
                            "  weight_years 追加: " + addYears + " 行\n" +
                            "  weight_odds  追加: " + addOdds + " 行\n\n" +
                            "[現在の状態]\n" +
                            "  weight_years 総行数: " + ny + "\n" +
                            "  weight_odds  総行数: " + no + "\n\n" +
                            (string.IsNullOrEmpty(missing)
                                ? "すべての土台テーブルが存在します。"
                                : ("不足テーブル: " + missing + "\n→ DBパスが違っていないか確認してください。\nDB: " + GetDbPath())),
                            "RGS土台作成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[RGS土台作成] エラー: " + ex);
                MessageBox.Show("RGS土台作成でエラー: " + ex.Message,
                    "RGS土台作成", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // === 共通ロジック：当日の 結果・オッズ を"静かに"保存（MessageBoxなし）===

        // 結果（result_min）を作成・補完して件数を返す
        private (int races, int inserted, int existed) SaveResultsForDay(string ymd)
        {
            int inserted = 0, existed = 0, races = 0;

            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureRaceSchemaV1(con);

                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;

                    cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS result_min(
  race_key  TEXT NOT NULL,
  horse_no  INTEGER NOT NULL,
  finish    INTEGER,
  pay_win   INTEGER,
  pay_place INTEGER,
  PRIMARY KEY(race_key, horse_no)
);
CREATE INDEX IF NOT EXISTS idx_result_min_race ON result_min(race_key);";
                    cmd.ExecuteNonQuery();

                    var rks = new List<string>();
                    using (var c2 = con.CreateCommand())
                    {
                        c2.CommandText = "SELECT race_key FROM race WHERE ymd=@ymd ORDER BY jyo, race_no;";
                        c2.Parameters.AddWithValue("@ymd", ymd);
                        using (var rd = c2.ExecuteReader())
                            while (rd.Read()) rks.Add(Convert.ToString(rd["race_key"]));
                    }
                    races = rks.Count;

                    using (var chk = con.CreateCommand())
                    using (var ins = con.CreateCommand())
                    {
                        chk.CommandText = "SELECT 1 FROM result_min WHERE race_key=@rk AND horse_no=@hn LIMIT 1;";
                        var pRkC = chk.CreateParameter(); pRkC.ParameterName = "@rk"; chk.Parameters.Add(pRkC);
                        var pHnC = chk.CreateParameter(); pHnC.ParameterName = "@hn"; chk.Parameters.Add(pHnC);

                        ins.CommandText = "INSERT OR IGNORE INTO result_min(race_key, horse_no) VALUES(@rk,@hn);";
                        var pRkI = ins.CreateParameter(); pRkI.ParameterName = "@rk"; ins.Parameters.Add(pRkI);
                        var pHnI = ins.CreateParameter(); pHnI.ParameterName = "@hn"; ins.Parameters.Add(pHnI);

                        for (int i = 0; i < rks.Count; i++)
                        {
                            var rk = rks[i];
                            for (int hn = 1; hn <= 18; hn++)
                            {
                                pRkC.Value = rk; pHnC.Value = hn;
                                bool exists = chk.ExecuteScalar() != null;

                                pRkI.Value = rk; pHnI.Value = hn;
                                int n = ins.ExecuteNonQuery();

                                if (!exists && n > 0) inserted++; else existed++;
                            }
                        }
                    }
                    tx.Commit();
                }
            }
            return (races, inserted, existed);
        }

        // オッズ（odds_last）を作成・補完して件数を返す
        private (int races, int inserted, int existed) SaveOddsForDay(string ymd)
        {
            int inserted = 0, existed = 0, races = 0;
            string tsNow = DateTime.Now.ToString("yyyyMMddHHmmss");

            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureRaceSchemaV1(con);

                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;

                    cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS odds_last(
  race_key TEXT NOT NULL,
  horse_no INTEGER NOT NULL,
  ts       TEXT,
  win      REAL,
  place    REAL,
  PRIMARY KEY(race_key, horse_no)
);";
                    cmd.ExecuteNonQuery();

                    var rks = new List<string>();
                    using (var c2 = con.CreateCommand())
                    {
                        c2.CommandText = "SELECT race_key FROM race WHERE ymd=@ymd ORDER BY jyo, race_no;";
                        c2.Parameters.AddWithValue("@ymd", ymd);
                        using (var rd = c2.ExecuteReader())
                            while (rd.Read()) rks.Add(Convert.ToString(rd["race_key"]));
                    }
                    races = rks.Count;

                    using (var chk = con.CreateCommand())
                    using (var ins = con.CreateCommand())
                    {
                        chk.CommandText = "SELECT 1 FROM odds_last WHERE race_key=@rk AND horse_no=@hn LIMIT 1;";
                        var pRkC = chk.CreateParameter(); pRkC.ParameterName = "@rk"; chk.Parameters.Add(pRkC);
                        var pHnC = chk.CreateParameter(); pHnC.ParameterName = "@hn"; chk.Parameters.Add(pHnC);

                        ins.CommandText = "INSERT OR IGNORE INTO odds_last(race_key, horse_no, ts) VALUES(@rk,@hn,@ts);";
                        var pRkI = ins.CreateParameter(); pRkI.ParameterName = "@rk"; ins.Parameters.Add(pRkI);
                        var pHnI = ins.CreateParameter(); pHnI.ParameterName = "@hn"; ins.Parameters.Add(pHnI);
                        var pTsI = ins.CreateParameter(); pTsI.ParameterName = "@ts"; ins.Parameters.Add(pTsI);

                        for (int i = 0; i < rks.Count; i++)
                        {
                            var rk = rks[i];
                            for (int hn = 1; hn <= 18; hn++)
                            {
                                pRkC.Value = rk; pHnC.Value = hn;
                                bool exists = chk.ExecuteScalar() != null;

                                pRkI.Value = rk; pHnI.Value = hn; pTsI.Value = tsNow;
                                int n = ins.ExecuteNonQuery();

                                if (!exists && n > 0) inserted++; else existed++;
                            }
                        }
                    }
                    tx.Commit();
                }
            }
            return (races, inserted, existed);
        }
        // ====== 当日のオッズを時刻付きでスナップ保存（odds_min） ======
        private (int races, int inserted, int existed, string ts) SnapshotOddsForDay(string ymd)
        {
            // 例: 20250817121045（秒まで）… “この瞬間”を表すラベル
            string tsNow = DateTime.Now.ToString("yyyyMMddHHmmss"); // custom formatの公式解説あり。:contentReference[oaicite:0]{index=0}
            int races = 0, inserted = 0, existed = 0;

            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureRaceSchemaV1(con);   // race テーブル確認
                EnsureRgsBaseSchema(con);  // odds_min/odds_last など土台確認

                // 対象日のレースキー一覧
                var rks = new List<string>();
                using (var c = con.CreateCommand())
                {
                    c.CommandText = "SELECT race_key FROM race WHERE ymd=@d ORDER BY jyo, race_no;";
                    c.Parameters.AddWithValue("@d", ymd);
                    using (var rd = c.ExecuteReader())
                        while (rd.Read()) rks.Add(Convert.ToString(rd["race_key"]));
                }
                races = rks.Count;

                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;

                    // odds_last(最新) を、時刻 ts を付けて odds_min に“写真保存”
                    // 主キーは (race_key, horse_no, ts)。同じ秒にもう一度押すと重複→ IGNORE（SQLiteの INSERT OR IGNORE 仕様）。:contentReference[oaicite:1]{index=1}
                    cmd.CommandText = @"
INSERT OR IGNORE INTO odds_min(race_key, horse_no, ts, win, place)
SELECT o.race_key, o.horse_no, @ts, o.win, o.place
  FROM odds_last o
  JOIN race r ON r.race_key = o.race_key
 WHERE r.ymd = @ymd;";
                    cmd.Parameters.AddWithValue("@ts", tsNow);
                    cmd.Parameters.AddWithValue("@ymd", ymd);

                    int before = CountOddsMinByTs(con, ymd, tsNow);
                    int n = cmd.ExecuteNonQuery(); // IGNORE分もカウントに含まれる点に注意。:contentReference[oaicite:2]{index=2}
                    int after = CountOddsMinByTs(con, ymd, tsNow);

                    inserted = Math.Max(0, after - before);
                    existed = Math.Max(0, n - inserted); // 目安（IGNORE 分）

                    tx.Commit();
                }
            }

            Log($"[odds_min snapshot] ymd={ymd} ts={tsNow} races={races} ins={inserted} exist={existed}");
            return (races, inserted, existed, tsNow);
        }

        // ts 単位で、当日の odds_min 件数を数える内部ヘルパー
        private int CountOddsMinByTs(SQLiteConnection con, string ymd, string ts)
        {
            using (var c = con.CreateCommand())
            {
                c.CommandText = @"
SELECT COUNT(*)
  FROM odds_min m
  JOIN race r ON r.race_key = m.race_key
 WHERE r.ymd=@y AND m.ts=@ts;";
                c.Parameters.AddWithValue("@y", ymd);
                c.Parameters.AddWithValue("@ts", ts);
                return Convert.ToInt32(c.ExecuteScalar() ?? 0);
            }
        }

        // ====== ボタンクリック：オッズ(スナップ) ======
        private void btnOddsSnap_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                var res = SnapshotOddsForDay(ymd);
                MessageBox.Show(
                    "【odds_min スナップ 完了】\n" +
                    $"対象日: {ymd}\n" +
                    $"レース数: {res.races}\n" +
                    $"追加INSERT: {res.inserted} / 既存スキップ(概算): {res.existed}\n" +
                    $"スナップ時刻(ts): {res.ts}\n\n" +
                    "ヒント: 同じ“秒”に連打すると、主キーが同じで IGNORE され 0 件になります。",
                    "オッズ(スナップ)", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("[odds_min snapshot] error " + ex);
                MessageBox.Show("odds_min スナップでエラー: " + ex.Message,
                    "オッズ(スナップ)", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // ====== 当日分の scores をダミー計算でUPSERT ======
        private (int races, int upserts) UpdateScoresForDay(string ymd)
        {
            int races = 0, upserts = 0;
            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureRaceSchemaV1(con);
                EnsureRgsBaseSchema(con); // scores 等の存在を確保

                // 対象日のレースキーを取得
                var rks = new List<string>();
                using (var c = con.CreateCommand())
                {
                    c.CommandText = "SELECT race_key FROM race WHERE ymd=@d ORDER BY jyo, race_no;";
                    c.Parameters.AddWithValue("@d", ymd);
                    using (var rd = c.ExecuteReader())
                        while (rd.Read()) rks.Add(Convert.ToString(rd["race_key"]));
                }
                races = rks.Count;

                using (var qOdds = con.CreateCommand())
                using (var ins = con.CreateCommand())
                using (var tx = con.BeginTransaction())
                {
                    qOdds.Transaction = tx;
                    qOdds.CommandText = @"
SELECT win, place FROM odds_last
 WHERE race_key=@rk AND horse_no=@hn LIMIT 1;";
                    var pORk = qOdds.CreateParameter(); pORk.ParameterName = "@rk"; qOdds.Parameters.Add(pORk);
                    var pOHn = qOdds.CreateParameter(); pOHn.ParameterName = "@hn"; qOdds.Parameters.Add(pOHn);

                    // 主キー(entry_key)に対して置換（UPSERT）
                    ins.Transaction = tx;
                    ins.CommandText = @"
INSERT OR REPLACE INTO scores(entry_key, race_key, horse_no, rgs, aas, ver, pop_tag)
VALUES(@ek, @rk, @hn, @rgs, @aas, @ver, @tag);";
                    var pEk = ins.CreateParameter(); pEk.ParameterName = "@ek"; ins.Parameters.Add(pEk);
                    var pRk = ins.CreateParameter(); pRk.ParameterName = "@rk"; ins.Parameters.Add(pRk);
                    var pHn = ins.CreateParameter(); pHn.ParameterName = "@hn"; ins.Parameters.Add(pHn);
                    var pRgs = ins.CreateParameter(); pRgs.ParameterName = "@rgs"; ins.Parameters.Add(pRgs);
                    var pAas = ins.CreateParameter(); pAas.ParameterName = "@aas"; ins.Parameters.Add(pAas);
                    var pVer = ins.CreateParameter(); pVer.ParameterName = "@ver"; ins.Parameters.Add(pVer);
                    var pTag = ins.CreateParameter(); pTag.ParameterName = "@tag"; ins.Parameters.Add(pTag);

                    string ver = "dummy-1.0";

                    for (int i = 0; i < rks.Count; i++)
                    {
                        string rk = rks[i];
                        for (int hn = 1; hn <= 18; hn++)
                        {
                            // 1) odds_last から win/place を読めたら使う
                            pORk.Value = rk; pOHn.Value = hn;
                            double? win = null, plc = null;
                            using (var rd = qOdds.ExecuteReader())
                            {
                                if (rd.Read())
                                {
                                    if (!(rd["win"] is DBNull)) win = Convert.ToDouble(rd["win"]);
                                    if (!(rd["place"] is DBNull)) plc = Convert.ToDouble(rd["place"]);
                                }
                            }

                            // 2) ダミーRGS/AASを作る
                            double rgs, aas; string tag;
                            if (win.HasValue && win.Value > 0.0)
                            {
                                // 低オッズほど高スコアに寄せる（簡易）
                                rgs = Math.Max(5, Math.Min(100, 120.0 / win.Value));
                                aas = Math.Max(5, Math.Min(100, 100.0 / Math.Sqrt(win.Value)));
                                if (win.Value <= 3.0) tag = "Fav";
                                else if (win.Value <= 10) tag = "Mid";
                                else tag = "Long";
                            }
                            else
                            {
                                // オッズ無し：race_key+馬番のSHA1から安定乱数っぽく
                                string seed = rk + ":" + hn.ToString("00");
                                string h = Sha1Hex(seed);
                                uint v = Convert.ToUInt32(h.Substring(0, 8), 16);
                                double u = (v + 0.5) / (uint.MaxValue + 1.0); // 0～1
                                rgs = 30 + 70 * (1.0 - u);   // 30～100
                                aas = 40 + 60 * (u);         // 40～100
                                tag = (u < 0.33) ? "Fav" : (u < 0.66) ? "Mid" : "Long";
                            }
                            rgs = Math.Round(rgs, 2);
                            aas = Math.Round(aas, 2);

                            // 3) UPSERT
                            string entryKey = rk + hn.ToString("00"); // EntryKey = RaceKey + 馬番(2桁)
                            pEk.Value = entryKey; pRk.Value = rk; pHn.Value = hn;
                            pRgs.Value = rgs; pAas.Value = aas; pVer.Value = ver; pTag.Value = tag;

                            upserts += ins.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                }
            }
            Log($"[scores dummy] ymd={ymd} races={races} upserts={upserts}");
            return (races, upserts);
        }

        // ====== ボタン：スコア更新(当日) ======
        private void btnSaveScores_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                var r = UpdateScoresForDay(ymd);
                MessageBox.Show(
                    "【scores ダミー更新 完了】\n" +
                    $"対象日: {ymd}\n" +
                    $"レース数: {r.races}\n" +
                    $"UPSERT件数: {r.upserts}（目安: R×18）\n\n" +
                    "※本実装のRGS/AASは次ステップで差し替えます。",
                    "scores更新(当日)", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("[scores dummy] エラー: " + ex);
                MessageBox.Show("scores更新でエラー: " + ex.Message,
                    "scores更新(当日)", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ====== 結果保存(当日) ======
        // ====== 結果保存(当日) ======
        private void btnSaveResult_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                var r = SaveResultsForDay(ymd);
                MessageBox.Show(
                    "【結果保存(当日) 完了】\n" +
                    $"対象日: {ymd}\n" +
                    $"レース数: {r.races}\n" +
                    $"新規INSERT: {r.inserted} / 既存スキップ: {r.existed}",
                    "結果保存(当日)", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("[結果保存(当日)] エラー: " + ex);
                MessageBox.Show("結果保存(当日)でエラー: " + ex.Message,
                    "結果保存(当日)", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ====== オッズ保存(直前) ======
        private void btnSaveOdds_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                var r = SaveOddsForDay(ymd);
                MessageBox.Show(
                    "【オッズ保存(直前) 完了】\n" +
                    $"対象日: {ymd}\n" +
                    $"レース数: {r.races}\n" +
                    $"新規INSERT: {r.inserted} / 既存スキップ: {r.existed}\n" +
                    "※win/place は次工程で更新します。",
                    "オッズ保存(直前)", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("[オッズ保存(直前)] エラー: " + ex);
                MessageBox.Show("オッズ保存(直前)でエラー: " + ex.Message,
                    "オッズ保存(直前)", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private double LoadAlphaFromKv(SQLiteConnection con)
        {
            using (var c = con.CreateCommand())
            {
                EnsureKv(con);
                c.CommandText = "SELECT val FROM kv WHERE key='alpha' LIMIT 1;";
                var v = c.ExecuteScalar();
                if (v == null || v == DBNull.Value) return 0.60; // 既定
                if (double.TryParse(v.ToString(), out var d))
                    return Math.Min(1.0, Math.Max(0.0, d));
                return 0.60;
            }
        }
        private void SaveAlphaToKv(SQLiteConnection con, double a)
        {
            using (var c = con.CreateCommand())
            {
                EnsureKv(con);
                c.CommandText = "INSERT OR REPLACE INTO kv(key,val) VALUES('alpha', @v);";
                c.Parameters.AddWithValue("@v", a.ToString("0.########"));
                c.ExecuteNonQuery();
            }
        }
        private (int entries, int updated, int inserted) CalcAasProxyForDay(string ymd)
        {
            int entries = 0, updated = 0, inserted = 0;

            var data = new List<(string rk, int hn, double win)>();
            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureRaceSchemaV1(con);
                EnsureRgsBaseSchema(con);

                // 対象日の最終オッズを取得
                using (var c = con.CreateCommand())
                {
                    c.CommandText = @"
SELECT o.race_key, o.horse_no, o.win
FROM odds_last o
JOIN race r ON r.race_key=o.race_key
WHERE r.ymd=@d AND o.win IS NOT NULL AND o.win>0;";
                    c.Parameters.AddWithValue("@d", ymd);
                    using (var rd = c.ExecuteReader())
                        while (rd.Read())
                            data.Add((Convert.ToString(rd[0]), Convert.ToInt32(rd[1]), Convert.ToDouble(rd[2])));
                }
                entries = data.Count;

                if (entries == 0) return (0, 0, 0);

                // 代理特徴量
                var hits = data.Select(x => 1.0 / x.win).ToArray();
                var rets = data.Select(x => Math.Log(1.0 + (1.0 / x.win))).ToArray(); // -log(odds)でもOK

                double Mean(double[] a) => a.Average();
                double Std(double[] a)
                {
                    var m = Mean(a);
                    var v = a.Select(vv => (vv - m) * (vv - m)).Average();
                    return Math.Sqrt(Math.Max(v, 1e-12));
                }
                var mh = Mean(hits); var sh = Std(hits);
                var mr = Mean(rets); var sr = Std(rets);

                // UPDATE/INSERT 準備
                using (var tx = con.BeginTransaction())
                using (var q = con.CreateCommand())
                using (var upd = con.CreateCommand())
                using (var ins = con.CreateCommand())
                {
                    q.Transaction = tx; upd.Transaction = tx; ins.Transaction = tx;

                    q.CommandText = "SELECT 1 FROM scores WHERE entry_key=@ek LIMIT 1;";
                    var pQ = q.CreateParameter(); pQ.ParameterName = "@ek"; q.Parameters.Add(pQ);

                    upd.CommandText = "UPDATE scores SET aas=@aas, ver=@v WHERE entry_key=@ek;";
                    var pUek = upd.CreateParameter(); pUek.ParameterName = "@ek"; upd.Parameters.Add(pUek);
                    var pUa = upd.CreateParameter(); pUa.ParameterName = "@aas"; upd.Parameters.Add(pUa);
                    var pUv = upd.CreateParameter(); pUv.ParameterName = "@v"; upd.Parameters.Add(pUv);

                    ins.CommandText = @"
INSERT INTO scores(entry_key, race_key, horse_no, rgs, aas, ver, pop_tag)
VALUES(@ek,@rk,@hn,NULL,@aas,@v,NULL);";
                    var pIek = ins.CreateParameter(); pIek.ParameterName = "@ek"; ins.Parameters.Add(pIek);
                    var pIrk = ins.CreateParameter(); pIrk.ParameterName = "@rk"; ins.Parameters.Add(pIrk);
                    var pIhn = ins.CreateParameter(); pIhn.ParameterName = "@hn"; ins.Parameters.Add(pIhn);
                    var pIa = ins.CreateParameter(); pIa.ParameterName = "@aas"; ins.Parameters.Add(pIa);
                    var pIv = ins.CreateParameter(); pIv.ParameterName = "@v"; ins.Parameters.Add(pIv);

                    foreach (var (rk, hn, win) in data)
                    {
                        double zHit = (1.0 / win - mh) / sh;
                        double zRet = (Math.Log(1.0 + (1.0 / win)) - mr) / sr;
                        double z = 0.65 * zHit + 0.35 * zRet;
                        double aas = Math.Max(0.0, Math.Min(100.0, 50.0 + 10.0 * z)); // ざっくり0..100

                        string ek = rk + hn.ToString("00");

                        pQ.Value = ek;
                        bool exists = (q.ExecuteScalar() != null);

                        if (exists)
                        {
                            pUek.Value = ek; pUa.Value = Math.Round(aas, 4); pUv.Value = "aas-proxy-1.0";
                            updated += upd.ExecuteNonQuery();
                        }
                        else
                        {
                            pIek.Value = ek; pIrk.Value = rk; pIhn.Value = hn;
                            pIa.Value = Math.Round(aas, 4); pIv.Value = "aas-proxy-1.0";
                            inserted += ins.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                }
            }
            return (entries, updated, inserted);
        }
        private void ApplyAlphaAndMarkForDay(string ymd, double alpha01)
        {
            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureRgsBaseSchema(con);

                // 対象日のレース一覧
                var rks = new List<string>();
                using (var c = con.CreateCommand())
                {
                    c.CommandText = "SELECT race_key FROM race WHERE ymd=@d ORDER BY jyo, race_no;";
                    c.Parameters.AddWithValue("@d", ymd);
                    using (var rd = c.ExecuteReader())
                        while (rd.Read()) rks.Add(Convert.ToString(rd[0]));
                }
                if (rks.Count == 0) return;

                string MarkByRank(int idx)
                {
                    if (idx == 0) return "◎";
                    if (idx == 1) return "○";
                    if (idx == 2) return "▲";
                    if (idx >= 3 && idx <= 5) return "△";
                    if (idx == 6) return "☆";
                    return null;
                }

                using (var tx = con.BeginTransaction())
                using (var q = con.CreateCommand())
                using (var u = con.CreateCommand())
                {
                    q.Transaction = tx; u.Transaction = tx;

                    q.CommandText = @"
SELECT entry_key, rgs, aas, horse_no
FROM scores
WHERE race_key=@rk;";
                    var pQrk = q.CreateParameter(); pQrk.ParameterName = "@rk"; q.Parameters.Add(pQrk);

                    u.CommandText = @"UPDATE scores SET pop_tag=@m, ver=@v WHERE entry_key=@ek;";
                    var pUek = u.CreateParameter(); pUek.ParameterName = "@ek"; u.Parameters.Add(pUek);
                    var pUm = u.CreateParameter(); pUm.ParameterName = "@m"; u.Parameters.Add(pUm);
                    var pUv = u.CreateParameter(); pUv.ParameterName = "@v"; u.Parameters.Add(pUv);

                    foreach (var rk in rks)
                    {
                        pQrk.Value = rk;
                        var rows = new List<(string ek, double? rgs, double? aas, int hn, double score)>();
                        using (var rd = q.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                string ek = Convert.ToString(rd["entry_key"]);
                                double? rgs = rd["rgs"] is DBNull ? (double?)null : Convert.ToDouble(rd["rgs"]);
                                double? aas = rd["aas"] is DBNull ? (double?)null : Convert.ToDouble(rd["aas"]);
                                int hn = rd["horse_no"] is DBNull ? 0 : Convert.ToInt32(rd["horse_no"]);

                                double rr = rgs ?? 50.0;
                                double aa = aas ?? 50.0;
                                double sc = alpha01 * rr + (1.0 - alpha01) * aa;

                                rows.Add((ek, rgs, aas, hn, sc));
                            }
                        }

                        var ordered = rows
                            .OrderByDescending(x => x.score)
                            .ThenByDescending(x => x.rgs ?? double.MinValue)
                            .ThenByDescending(x => x.aas ?? double.MinValue)
                            .ThenBy(x => x.ek, StringComparer.Ordinal)
                            .ToList();

                        for (int i = 0; i < ordered.Count; i++)
                        {
                            string mark = MarkByRank(i);
                            pUek.Value = ordered[i].ek;
                            pUm.Value = (object)(mark ?? (string)null) ?? DBNull.Value;
                            pUv.Value = $"mix-a{alpha01:0.00}";
                            u.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                }
            }
        }
        private void trackBarAlpha_ValueChanged(object sender, EventArgs e)
        {
            double a = trackBarAlpha.Value / 100.0;
            lblAlphaVal.Text = $"α={a:0.00}";

            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    SaveAlphaToKv(con, a);
                }
            }
            catch (Exception ex)
            {
                Log("[alpha change] " + ex);
            }
        }




        private void btnCalcAAS_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                var r = CalcAasProxyForDay(ymd);
                double a = 0.60;
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    a = LoadAlphaFromKv(con);
                }
                ApplyAlphaAndMarkForDay(ymd, a);

                MessageBox.Show(
                    "AAS計算（初期版）完了\n" +
                    $"対象日: {ymd}\n" +
                    $"対象エントリ: {r.entries}\n" +
                    $"UPDATE: {r.updated} / INSERT: {r.inserted}\n" +
                    $"α={a:0.00} で合成Score→印を更新しました。",
                    "AAS計算", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("AAS計算でエラー: " + ex.Message, "AAS計算", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Log("[AAS] " + ex);
            }
        }



        // フォーム本体の Click イベント用（今は空動作でOK）
        private void Form1_Click(object sender, EventArgs e)
        {
            // 何もしない（誤配線のエラー回避用）
        }


        // =========================
        // [ADD] 内蔵診断：SQLは内部だけ、rawスキャンで race_key サンプルも出力
        // =========================
        private void RunInternalDiagnostics()

        {
            string ymd = GetTargetYmd();
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var txtPath = Path.Combine(baseDir, "diag_" + ymd + ".txt");
            var csvPath = Path.Combine(baseDir, "diag_" + ymd + ".csv"); // 任意CSV

            int cntRaw = 0, cntDay = 0, cntHdr = 0, cntRace = 0;

            var sbMsg = new StringBuilder();
            var sbCsv = new StringBuilder();
            var sbHdr = new StringBuilder();
            var sbRace = new StringBuilder();
            var sbCompare = new StringBuilder();

            var sampleKeys = new List<string>();
            var seen = new HashSet<string>();

            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureRaRawTable(con);

                    // 件数
                    using (var c = con.CreateCommand())
                    {
                        c.CommandText = "SELECT COUNT(*) FROM ra_raw WHERE ymd=@d;";
                        c.Parameters.AddWithValue("@d", ymd);
                        cntRaw = Convert.ToInt32(c.ExecuteScalar() ?? 0);
                    }
                    using (var c = con.CreateCommand())
                    {
                        c.CommandText = "SELECT COUNT(*) FROM ra_day WHERE ymd=@d;";
                        c.Parameters.AddWithValue("@d", ymd);
                        cntDay = Convert.ToInt32(c.ExecuteScalar() ?? 0);
                    }
                    using (var c = con.CreateCommand())
                    {
                        c.CommandText = "SELECT COUNT(*) FROM race_hdr WHERE ymd=@d;";
                        c.Parameters.AddWithValue("@d", ymd);
                        cntHdr = Convert.ToInt32(c.ExecuteScalar() ?? 0);
                    }
                    using (var c = con.CreateCommand())
                    {
                        c.CommandText = "SELECT COUNT(*) FROM race WHERE ymd=@d;";
                        c.Parameters.AddWithValue("@d", ymd);
                        cntRace = Convert.ToInt32(c.ExecuteScalar() ?? 0);
                    }

                    // jyo別（race_hdr / race）
                    var cmp = BuildJyoCompare(con, ymd);
                    sbHdr = cmp.Item1;
                    sbRace = cmp.Item2;
                    sbCompare = cmp.Item3;

                    // ra_day.raw → race_key 抽出（重複排除）
                    using (var c = con.CreateCommand())
                    {
                        c.CommandText = "SELECT raw, file FROM ra_day WHERE ymd=@d;";
                        c.Parameters.Clear();
                        c.Parameters.AddWithValue("@d", ymd);

                        using (var r = c.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                var raw = Convert.ToString(r[0]);
                                var file = Convert.ToString(r[1]);
                                var list = FindRaceKeysAll(raw, ymd, file);

                                for (int i = 0; i < list.Count; i++)
                                {
                                    var rk = list[i].RaceKey;
                                    if (seen.Add(rk))
                                    {
                                        sampleKeys.Add(rk);
                                        if (sampleKeys.Count >= 60) break; // サンプル上限
                                    }
                                }

                                if (sampleKeys.Count >= 60) break; // ← while 抜け
                            } // ← while を閉じる
                        }     // ← using (var r = ...) を閉じる
                    }         // ← using (var c = con.CreateCommand()) を閉じる
                }             // ← using (var con = new SQLiteConnection(...)) を閉じる
            }                 // ← try を閉じる
            catch (Exception ex)
            {
                MessageBox.Show("診断中にエラー: " + ex.Message);
                Log("[DiagError] " + ex);
            }
            // =========================
            // [ADD] 診断結果の出力
            // =========================
            try
            {
                // 件数まとめ
                var sb = new StringBuilder();
                sb.AppendLine("=== 内蔵診断 ===");
                sb.AppendLine("日付: " + ymd);
                sb.AppendLine("ra_raw : " + cntRaw);
                sb.AppendLine("ra_day : " + cntDay);
                sb.AppendLine("race_hdr : " + cntHdr);
                sb.AppendLine("race : " + cntRace);
                sb.AppendLine();

                sb.AppendLine("[開催別レース数]");
                sb.AppendLine("race_hdr: " + sbHdr.ToString());
                sb.AppendLine("race    : " + sbRace.ToString());
                sb.AppendLine("比較    : " + sbCompare.ToString());
                sb.AppendLine();

                sb.AppendLine("[race_keyサンプル]");
                foreach (var rk in sampleKeys)
                {
                    sb.AppendLine(rk);
                }

                // MessageBox 出力
                MessageBox.Show(sb.ToString(), "診断結果");

                // ファイル出力
                File.WriteAllText(txtPath, sb.ToString(), Encoding.UTF8);

                // CSV簡易出力
                var sbCsvOut = new StringBuilder();
                sbCsvOut.AppendLine("table,count");
                sbCsvOut.AppendLine("ra_raw," + cntRaw);
                sbCsvOut.AppendLine("ra_day," + cntDay);
                sbCsvOut.AppendLine("race_hdr," + cntHdr);
                sbCsvOut.AppendLine("race," + cntRace);
                sbCsvOut.AppendLine();
                sbCsvOut.AppendLine("jyo,hdr,race");
                sbCsvOut.Append(sbCompare.ToString());

                File.WriteAllText(csvPath, sbCsvOut.ToString(), Encoding.UTF8);
            }
            catch (Exception ex2)
            {
                MessageBox.Show("診断出力エラー: " + ex2.Message);
                Log("[DiagOutError] " + ex2);
            }

        }

        // ★←ここに貼る（ワンボタン実行の本体） // [ADD]
        private void btnRunDaily_Click(object sender, EventArgs e)
        {
            if (System.Threading.Interlocked.Exchange(ref _isDailyRunning, 1) == 1)
            {
                MessageBox.Show("ワンボタン実行はすでに動いています。終わるまで待ってね。");
                return;
            }
            var btn = sender as Button;
            if (btn != null) btn.Enabled = false;
            this.UseWaitCursor = true;
            try
            {
                Log("[RunDaily] start ymd=" + GetTargetYmd());

                // 1) RA保存(当日)
                btnSaveRA_Click(this, EventArgs.Empty);
                Application.DoEvents();

                // 2) ra_day抽出
                btnTest_Click(this, EventArgs.Empty);
                Application.DoEvents();

                // 3) 開催日→RACE一括
                btnOneClickDay_Click(this, EventArgs.Empty);
                Application.DoEvents();

                // 4) 内蔵診断
                RunInternalDiagnostics();
                Application.DoEvents();

                // 5) ログを開く
                btnOpenLog_Click(this, EventArgs.Empty);

                Log("[RunDaily] done");
            }
            catch (Exception ex)
            {
                Log("[RunDaily] error: " + ex);
                MessageBox.Show("ワンボタン実行でエラー: " + ex.Message, "RunDaily",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (btn != null) btn.Enabled = true;
                this.UseWaitCursor = false;
                System.Threading.Interlocked.Exchange(ref _isDailyRunning, 0);
            }
        }

        private void btnRefreshOddsResults_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                this.UseWaitCursor = true;
                UpdateResultsFromJV(ymd);  // ← 前の手順で貼った“器”関数
                UpdateOddsFromJV(ymd);     // ← 同上
                MessageBox.Show("当日の結果・オッズを更新しました。");
            }
            catch (Exception ex) { Log("[RefreshOddsResults] " + ex); MessageBox.Show("更新エラー: " + ex.Message); }
            finally { this.UseWaitCursor = false; }
            System.Threading.Interlocked.Exchange(ref _isDailyRunning, 0); // ★実行中フラグを戻す

        }
        private void UpdateResultsFromJV(string ymd)
        {
            var r = SaveResultsForDay(ymd);  // ← 既に貼ってある共通関数
            Log($"[ResultsUpdate] ymd={ymd} races={r.races} ins={r.inserted} exist={r.existed}");
        }

        private void UpdateOddsFromJV(string ymd)
        {
            var r = SaveOddsForDay(ymd);     // ← 既に貼ってある共通関数
            Log($"[OddsUpdate] ymd={ymd} races={r.races} ins={r.inserted} exist={r.existed}");
        }

        // 当日一覧を開く
        private void btnOpenDayList_Click(object sender, EventArgs e)
        {
            try
            {
                string ymd = GetTargetYmd();

                // ▼ RaceListForm のコンストラクタが (string ymd, string conn) を受ける想定
                using (var f = new RaceListForm(ymd, GetConnString()))
                {
                    f.StartPosition = FormStartPosition.CenterParent;
                    f.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                Log("[OpenDayList] " + ex);
                MessageBox.Show("当日一覧を開けませんでした: " + ex.Message);
            }
        }
        private string GetActiveVerForRaceList()
        {
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureKv(con);
                    using (var c = con.CreateCommand())
                    {
                        c.CommandText = "SELECT val FROM kv WHERE key='active_ver' LIMIT 1;";
                        var v = c.ExecuteScalar();
                        var s = (v == null || v == DBNull.Value) ? "" : Convert.ToString(v);
                        return string.IsNullOrWhiteSpace(s) ? "default" : s;
                    }
                }
            }
            catch
            {
                return "default";
            }
        }


        // 最近N日分を ra_raw → ra_day → race_hdr → race まで一気に作る（ダイアログは最後に1回だけ）
        private void btnBuildRecent_Click(object sender, EventArgs e)
        {
            // 必要ならここを 365 に変えるだけで“1年分”対応
            int days = 90;

            this.UseWaitCursor = true;
            try
            {
                var msg = BuildRecentRace(days);
                MessageBox.Show(msg, "最近N日→RACE一括", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("[最近N日一括] " + ex);
                MessageBox.Show("最近N日一括でエラー: " + ex.Message);
            }
            finally
            {
                this.UseWaitCursor = false;
            }
        }

        // ra_raw に入っている“最近N日”の ymd を順番に処理して race まで反映
        private string BuildRecentRace(int days)
        {
            string ymdFrom = DateTime.Today.AddDays(-days).ToString("yyyyMMdd");
            int totalDays = 0, totalHdrNew = 0, totalHdrSkip = 0, totalRaceIns = 0;

            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureFixYmdOnce(con);
                EnsureRaceSchemaV1(con);

                // 1) 対象日一覧（ra_raw に存在する日だけ）
                var daysList = new List<string>();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                SELECT ymd, COUNT(*) AS cnt
                  FROM ra_raw
                 WHERE ymd >= @from
                 GROUP BY ymd
                 ORDER BY ymd;";
                    cmd.Parameters.AddWithValue("@from", ymdFrom);
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read()) daysList.Add(Convert.ToString(rd["ymd"]));
                }

                foreach (var ymd in daysList)
                {
                    totalDays++;
                    // 2) ra_day を作り直し（その日の分だけ）
                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;

                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS ra_day(
  id   TEXT PRIMARY KEY,
  ymd  TEXT NOT NULL,
  file TEXT,
  ts   TEXT,
  raw  TEXT NOT NULL
);";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "DELETE FROM ra_day;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
INSERT OR REPLACE INTO ra_day(id, ymd, file, ts, raw)
SELECT id, ymd, file, ts, raw
  FROM ra_raw
 WHERE ymd = @d;";
                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@d", ymd);
                        cmd.ExecuteNonQuery();

                        tx.Commit();
                    }

                    // 3) ra_day → race_hdr 抽出（FindRaceKeysAll を使う）＆ race にも upsert
                    int hdrNew = 0, hdrSkip = 0, raceIns = 0;

                    using (var tx = con.BeginTransaction())
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.Transaction = tx;

                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS race_hdr(
  race_key TEXT PRIMARY KEY,
  ymd      TEXT NOT NULL,
  jyo      TEXT NOT NULL,
  race_no  INTEGER NOT NULL,
  src_id   TEXT,
  file     TEXT,
  ts       TEXT
);";
                        cmd.ExecuteNonQuery();

                        using (var rdCmd = con.CreateCommand())
                        {
                            rdCmd.CommandText = "SELECT id, ymd, file, ts, raw FROM ra_day ORDER BY id;";
                            using (var rd = rdCmd.ExecuteReader())
                            {
                                while (rd.Read())
                                {
                                    string id = Convert.ToString(rd["id"]);
                                    string file = Convert.ToString(rd["file"]);
                                    string ts = Convert.ToString(rd["ts"]);
                                    string raw = Convert.ToString(rd["raw"]);

                                    var keys = FindRaceKeysAll(raw, ymd);
                                    for (int i = 0; i < keys.Count; i++)
                                    {
                                        var k = keys[i];
                                        cmd.CommandText = @"
INSERT OR IGNORE INTO race_hdr(race_key, ymd, jyo, race_no, src_id, file, ts)
VALUES(@rk, @ymd, @jyo, @no, @id, @file, @ts);";
                                        cmd.Parameters.Clear();
                                        cmd.Parameters.AddWithValue("@rk", k.RaceKey);
                                        cmd.Parameters.AddWithValue("@ymd", ymd);
                                        cmd.Parameters.AddWithValue("@jyo", k.Jyo);
                                        cmd.Parameters.AddWithValue("@no", k.RaceNo);
                                        cmd.Parameters.AddWithValue("@id", id);
                                        cmd.Parameters.AddWithValue("@file", file ?? "");
                                        cmd.Parameters.AddWithValue("@ts", ts ?? "");
                                        int n = cmd.ExecuteNonQuery();
                                        if (n > 0) hdrNew++; else hdrSkip++;

                                        // race に最低限の情報を upsert
                                        cmd.CommandText = @"
INSERT OR IGNORE INTO race(race_key, ymd, jyo, race_no)
VALUES(@rk2, @ymd2, @jyo2, @no2);";
                                        cmd.Parameters.Clear();
                                        cmd.Parameters.AddWithValue("@rk2", k.RaceKey);
                                        cmd.Parameters.AddWithValue("@ymd2", ymd);
                                        cmd.Parameters.AddWithValue("@jyo2", k.Jyo);
                                        cmd.Parameters.AddWithValue("@no2", k.RaceNo);
                                        raceIns += cmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }
                        tx.Commit();
                    }

                    totalHdrNew += hdrNew;
                    totalHdrSkip += hdrSkip;
                    totalRaceIns += raceIns;

                    Log($"[最近N日→RACE] {ymd}  hdr_new={hdrNew} skip={hdrSkip} race_ins={raceIns}");
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("【最近N日→RACE 一括 完了】");
            sb.AppendLine($"対象期間: {ymdFrom} ～ {DateTime.Today:yyyyMMdd}");
            sb.AppendLine($"処理日数: {totalDays}");
            sb.AppendLine($"race_hdr 新規: {totalHdrNew}  /  既存スキップ: {totalHdrSkip}");
            sb.AppendLine($"race INSERT: {totalRaceIns}");
            return sb.ToString();
        }

        // ========== 印（MVP：ボタン手動配置版） ==========

        private void EnsureMarksSchema(SQLiteConnection con)
        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS marks(
  entry_key  TEXT PRIMARY KEY,          -- RaceKey(12)+HorseNo(2)
  race_key   TEXT NOT NULL,
  horse_no   INTEGER NOT NULL,
  score      REAL,
  rgs        REAL,
  aas        REAL,
  rank       INTEGER,
  mark       TEXT,
  alpha      REAL,
  updated_at TEXT
);
CREATE INDEX IF NOT EXISTS idx_marks_race ON marks(race_key);";
                cmd.ExecuteNonQuery();
            }
        }

        // ★印ルール：1:◎, 2:○, 3:▲, 4–6:△, 7:☆（それ以外は空）
        private static string MarkForRank(int rank)
        {
            if (rank == 1) return "◎";
            if (rank == 2) return "○";
            if (rank == 3) return "▲";
            if (rank >= 4 && rank <= 6) return "△";
            if (rank == 7) return "☆";
            return "";
        }

        // 当日の scores を読み、合成スコアで並べて marks にUPSERT（冪等）
        private (int races, int upserts) UpdateMarksForDay(string ymd, double alpha)
        {
            int upserts = 0, races = 0;

            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureRaceSchemaV1(con);
                EnsureRgsBaseSchema(con);
                EnsureMarksSchema(con);

                // 対象レース一覧
                var raceKeys = new List<string>();
                using (var c = con.CreateCommand())
                {
                    c.CommandText = "SELECT race_key FROM race WHERE ymd=@d ORDER BY jyo, race_no;";
                    c.Parameters.AddWithValue("@d", ymd);
                    using (var rd = c.ExecuteReader())
                        while (rd.Read()) raceKeys.Add(Convert.ToString(rd[0]));
                }
                races = raceKeys.Count;

                using (var tx = con.BeginTransaction())
                using (var sel = con.CreateCommand())
                using (var ins = con.CreateCommand())
                {
                    sel.Transaction = tx;
                    ins.Transaction = tx;

                    sel.CommandText = @"
SELECT horse_no, rgs, aas
FROM scores
WHERE race_key=@rk
ORDER BY horse_no;";
                    var pRk = sel.CreateParameter(); pRk.ParameterName = "@rk"; sel.Parameters.Add(pRk);

                    // REPLACE は "INSERT OR REPLACE" の別名（主キー衝突時に置換）:contentReference[oaicite:5]{index=5}
                    ins.CommandText = @"
INSERT OR REPLACE INTO marks(entry_key, race_key, horse_no, score, rgs, aas, rank, mark, alpha, updated_at)
VALUES(@ek, @rk2, @hn, @sc, @rgs, @aas, @rn, @mk, @al, @ts);";
                    var pEk = ins.CreateParameter(); pEk.ParameterName = "@ek"; ins.Parameters.Add(pEk);
                    var pRk2 = ins.CreateParameter(); pRk2.ParameterName = "@rk2"; ins.Parameters.Add(pRk2);
                    var pHn = ins.CreateParameter(); pHn.ParameterName = "@hn"; ins.Parameters.Add(pHn);
                    var pSc = ins.CreateParameter(); pSc.ParameterName = "@sc"; ins.Parameters.Add(pSc);
                    var pRg = ins.CreateParameter(); pRg.ParameterName = "@rgs"; ins.Parameters.Add(pRg);
                    var pAs = ins.CreateParameter(); pAs.ParameterName = "@aas"; ins.Parameters.Add(pAs);
                    var pRn = ins.CreateParameter(); pRn.ParameterName = "@rn"; ins.Parameters.Add(pRn);
                    var pMk = ins.CreateParameter(); pMk.ParameterName = "@mk"; ins.Parameters.Add(pMk);
                    var pAl = ins.CreateParameter(); pAl.ParameterName = "@al"; ins.Parameters.Add(pAl);
                    var pTs = ins.CreateParameter(); pTs.ParameterName = "@ts"; ins.Parameters.Add(pTs);

                    string ts = DateTime.Now.ToString("yyyyMMddHHmmss"); // カスタム日付書式 :contentReference[oaicite:6]{index=6}

                    foreach (var rk in raceKeys)
                    {
                        pRk.Value = rk;

                        var rows = new List<(int hn, double rgs, double aas, double score)>();
                        using (var rd = sel.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                int hn = Convert.ToInt32(rd["horse_no"]);
                                double rgs = rd["rgs"] == DBNull.Value ? 0.0 : Convert.ToDouble(rd["rgs"]);
                                double aas = rd["aas"] == DBNull.Value ? 0.0 : Convert.ToDouble(rd["aas"]);
                                double sc = alpha * rgs + (1.0 - alpha) * aas;
                                rows.Add((hn, rgs, aas, sc));
                            }
                        }

                        var ranked = rows.OrderByDescending(x => x.score)
                                         .Select((x, i) => new { x.hn, x.rgs, x.aas, x.score, rank = i + 1, mark = MarkForRank(i + 1) })
                                         .ToList();

                        foreach (var r in ranked)
                        {
                            string ek = rk + r.hn.ToString("00");
                            pEk.Value = ek; pRk2.Value = rk; pHn.Value = r.hn;
                            pSc.Value = r.score; pRg.Value = r.rgs; pAs.Value = r.aas;
                            pRn.Value = r.rank; pMk.Value = r.mark; pAl.Value = alpha; pTs.Value = ts;

                            upserts += ins.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                }
            }
            return (races, upserts);
        }

        // DataGridView へ当日の印を表示（DataTableを DataSource に割当） :contentReference[oaicite:7]{index=7}
        private void ShowMarksGrid(string ymd)
        {
            try
            {
                var sql = @"
SELECT r.ymd, r.jyo, r.race_no,
       m.horse_no, m.score, m.rank, m.mark, m.alpha, m.rgs, m.aas
FROM marks m
JOIN race r ON r.race_key = m.race_key
WHERE r.ymd = @d
ORDER BY r.jyo, r.race_no, m.rank;";
                using (var con = new SQLiteConnection(GetConnString()))
                using (var da = new SQLiteDataAdapter(sql, con))
                {
                    da.SelectCommand.Parameters.AddWithValue("@d", ymd);
                    var dt = new System.Data.DataTable();
                    da.Fill(dt);

                    dgvMarks.AutoGenerateColumns = true;
                    dgvMarks.DataSource = dt;
                    // 一覧の並びを固定：ymd → jyo → race_no → rank
                    if (dgvMarks.DataSource is System.Data.DataTable t)
                    {
                        t.DefaultView.Sort = "ymd ASC, jyo ASC, race_no ASC, rank ASC";
                        dgvMarks.DataSource = t.DefaultView;
                    }


                    dgvMarks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                }
            }
            catch (Exception ex)
            {
                Log("[ShowMarksGrid] " + ex);
                MessageBox.Show("印の一覧を表示できませんでした: " + ex.Message);
            }
        }

        // クリックハンドラ（デザイナで割り当て）
        private void btnMakeMarks_Click(object sender, EventArgs e)
        {
            try
            {
                string ymd = GetTargetYmd();
                double alpha = (double)nudAlpha.Value;  // NumericUpDown の現在値（小数桁や刻みはプロパティで設定） :contentReference[oaicite:8]{index=8}
                var res = UpdateMarksForDay(ymd, alpha);
                ShowMarksGrid(ymd);

                MessageBox.Show(
                    "【印作成 完了】\n" +
                    $"対象日: {ymd}\n" +
                    $"レース数: {res.races}\n" +
                    $"UPSERT件数: {res.upserts}（目安: R×18）\n\n" +
                    "※同じ日付で再実行しても、主キー一致は置き換え(REPLACE)で重複しません。",
                    "印作成(当日)", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("[MakeMarks] " + ex);
                MessageBox.Show("印作成でエラー: " + ex.Message);
            }
            SaveAlphaToKv(nudAlpha.Value);

        }
        // Form1.cs のクラス内（他のイベントと同じ場所）
        private void dgvMarks_CellContentClick(object sender, System.Windows.Forms.DataGridViewCellEventArgs e)
        {
            // 例：セル座標をログに出すだけ（必要なら好きな処理に差し替え）
            // ※ e.RowIndex / e.ColumnIndex が -1 のときはヘッダ行
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                // ここに処理を書く（たとえばセル値を読むなど）
                // var val = dgvMarks[e.ColumnIndex, e.RowIndex]?.Value;
            }
        }
        // （貼り付け）αの保存・読込ユーティリティ
        private void SaveAlphaToKv(decimal a)
        {
            using (var con = new System.Data.SQLite.SQLiteConnection(GetConnString()))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"CREATE TABLE IF NOT EXISTS kv(key TEXT PRIMARY KEY, val TEXT);";
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = @"INSERT OR REPLACE INTO kv(key, val) VALUES('alpha', @v);";
                    cmd.Parameters.AddWithValue("@v", a.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    cmd.ExecuteNonQuery();
                }
            }
        }
        private decimal LoadAlphaFromKvOrDefault(decimal def)
        {
            using (var con = new System.Data.SQLite.SQLiteConnection(GetConnString()))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"CREATE TABLE IF NOT EXISTS kv(key TEXT PRIMARY KEY, val TEXT);";
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = @"SELECT val FROM kv WHERE key='alpha' LIMIT 1;";
                    var v = cmd.ExecuteScalar() as string;
                    if (decimal.TryParse(v, System.Globalization.NumberStyles.Any,
                                         System.Globalization.CultureInfo.InvariantCulture, out var d))
                        return d;
                }
            }
            return def;
        }

        // 末尾に追加：オッズ器 初期化ボタン

        // === Step11: 起動時にボタン結線を保証 ===
        private void Form1_Load(object sender, EventArgs e)
        {
            WireOddsInitIfMissing();
            LogLine("[Step11] btnOddsInit wired on Load.");
            UpdatePremiumButtonText();
        }

        /// <summary>
        /// デザイナ設定が飛んでいても Click を保証する（子孫まで検索）
        /// </summary>
        private void WireOddsInitIfMissing()
        {
            var btn = this.Controls.Find("btnOddsInit", true)
                       .FirstOrDefault() as System.Windows.Forms.Button;
            if (btn != null)
            {
                btn.Click -= btnOddsInit_Click; // 二重結線防止
                btn.Click += btnOddsInit_Click; // 明示結線
            }
        }

        // === Step11: 「オッズ器を作る」クリック ===
        // === Step11: 「オッズ器を作る」クリック（完全修飾名版） ===
        private void btnOddsInit_Click(object sender, EventArgs e)
        {
            System.Windows.Forms.MessageBox.Show("オッズ器の準備を開始します。", "Rgsapp");
            try
            {
                var picker = this.Controls.Find("dtpYmd", true).FirstOrDefault() as System.Windows.Forms.DateTimePicker;
                var target = picker != null ? picker.Value : DateTime.Today;
                var ymd = target.ToString("yyyyMMdd");

                var dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jvd_empty.db");
                if (!System.IO.File.Exists(dbPath))
                    System.Data.SQLite.SQLiteConnection.CreateFile(dbPath);

                var cs = $"Data Source={dbPath};Version=3;Cache=Shared;Journal Mode=WAL;Synchronous=NORMAL;";
                using (var con = new System.Data.SQLite.SQLiteConnection(cs))
                {
                    con.Open();
                    Rgsapp.Data.DataAccessOdds.EnsureOddsMinSchema(con, LogLine);
                    int seeded = Rgsapp.Data.DataAccessOdds.SeedOddsMinSlots(con, ymd, LogLine);
                    LogLine($"[Step11] odds_min ready. seeded={seeded}, date={ymd}");
                }
                System.Windows.Forms.MessageBox.Show("odds_min の準備が完了しました。", "Rgsapp");
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.ToString(), "Step11 ERROR");
                LogLine("[Step11][ERROR] " + ex);
            }
        }



        // === 補助ログ：txtLog がなくても Debug 出力する ===
        private void LogLine(string message)
        {
            var tb = this.Controls.Find("txtLog", true).FirstOrDefault() as System.Windows.Forms.TextBox;
            string line = $"{DateTime.Now:HH:mm:ss} {message}\r\n";
            if (tb != null) tb.AppendText(line);
            System.Diagnostics.Debug.WriteLine(line);
        }





        private void btnScoresDummy_Click(object sender, EventArgs e)
        {
            try
            {
                // 対象日（dtpYmd が無ければ今日）
                var picker = this.Controls.Find("dtpYmd", true).FirstOrDefault() as System.Windows.Forms.DateTimePicker;
                var ymd = (picker != null ? picker.Value : DateTime.Today).ToString("yyyyMMdd");

                // α（numAlpha が無ければ 0.60）
                double alpha = 0.60;
                var nud = this.Controls.Find("numAlpha", true).FirstOrDefault() as System.Windows.Forms.NumericUpDown;
                if (nud != null) alpha = (double)nud.Value;
                if (alpha < 0) alpha = 0; if (alpha > 1) alpha = 1;

                // DB接続
                var dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jvd_empty.db");
                var cs = $"Data Source={dbPath};Version=3;Cache=Shared;Journal Mode=WAL;Synchronous=NORMAL;";

                using (var con = new System.Data.SQLite.SQLiteConnection(cs))
                {
                    con.Open();

                    // SQLiteバージョン（見える化）
                    string ver;
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = "SELECT sqlite_version();";
                        ver = cmd.ExecuteScalar()?.ToString() ?? "(unknown)";
                    }
                    LogLine($"[scores] sqlite_version() = {ver}  (互換SQLを使用)");

                    // ダミースコア保存（互換SQL版）
                    int n = global::Rgsapp.Data.DataAccessScores.SaveScoresDummy(con, ymd, alpha, LogLine);
                    LogLine($"[Step12] SaveScoresDummy done. upsert={n}, alpha={alpha:F2}, ymd={ymd}");

                    // ここで詳細もメッセージボックスに表示
                    System.Windows.Forms.MessageBox.Show(
                        $"SQLite={ver}\r\nupsert={n}\r\nalpha={alpha:F2}\rymd={ymd}",
                        "Rgsapp（ダミースコア詳細）");
                }
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.ToString(), "Step12 ERROR");
                LogLine("[Step12][ERROR] " + ex);
            }
        }

        // === [ADD] 速報スナップ用フィールド ===
        private System.Windows.Forms.Timer _oddsTimer;
        private string _snapYmd = null;
        private bool _isSnapRunning = false;
        private int _snapBusy = 0; // 再入防止

        // JVLink 遅延生成（参照だけあれば実行時に未インストールでもビルド可）
        private JVDTLabLib.JVLinkClass _jv;
        private JVDTLabLib.JVLinkClass GetJv()
        {
            if (_jv == null) _jv = new JVDTLabLib.JVLinkClass();
            return _jv;
        }



        // 画面: スナップ開始
        private void btnOddsSnapStart_Click(object sender, EventArgs e)
        {
            try
            {
                // 対象日
                var picker = this.Controls.Find("dtpYmd", true).FirstOrDefault() as System.Windows.Forms.DateTimePicker;
                _snapYmd = (picker != null ? picker.Value : DateTime.Today).ToString("yyyyMMdd");

                // 周期（秒）
                int sec = 30;
                var nud = this.Controls.Find("numOddsSnapSec", true).FirstOrDefault() as System.Windows.Forms.NumericUpDown;
                if (nud != null) sec = (int)nud.Value;

                if (_oddsTimer == null)
                {
                    _oddsTimer = new System.Windows.Forms.Timer();
                    _oddsTimer.Tick += (s, ev) => CaptureOddsSnapshotOnce();
                }
                _oddsTimer.Interval = Math.Max(5, sec) * 1000;

                // JV 初期化（失敗しても後でシミュレーションに自動フォールバック）
                try { GetJv().JVInit(DefaultSid); } catch { /* ignore */ }

                _isSnapRunning = true;
                _oddsTimer.Start();

                LogLine("[snap] start ymd=" + _snapYmd + ", every=" + sec + "s → first shot now");

                // 最初の1回を即実行
                CaptureOddsSnapshotOnce();


                System.Windows.Forms.MessageBox.Show(
                    "オッズスナップを開始し、最初の1回を保存しました。以降はタイマーで継続します。",
                    "Rgsapp");
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.ToString(), "SnapStart ERROR");
                LogLine("[SnapStart][ERROR] " + ex);
            }
        }

        // 画面: スナップ停止
        private void btnOddsSnapStop_Click(object sender, EventArgs e)
        {
            try
            {
                if (_oddsTimer != null) _oddsTimer.Stop();
                _isSnapRunning = false;
                LogLine("[snap] stopped.");
                System.Windows.Forms.MessageBox.Show("スナップを停止しました。", "Rgsapp");
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.ToString(), "SnapStop ERROR");
                LogLine("[SnapStop][ERROR] " + ex);
            }
        }

        // 1回分の取得→保存
        private void CaptureOddsSnapshotOnce()
        {
            if (!_isSnapRunning || string.IsNullOrEmpty(_snapYmd)) return;
            if (System.Threading.Interlocked.Exchange(ref _snapBusy, 1) == 1) return; // 再入防止
            try
            {
                string ts = DateTime.Now.ToString("yyyyMMddHHmmss"); // 秒まで（主キー衝突を避ける）
                var rows = new List<OddsRow>();

                // 1) JV-Link OB31（単複・枠）にトライ。ダメなら false
                bool got = TryFetchOb31ForDay(_snapYmd, rows);

                // 2) 取れなければ既存 odds_last を少し揺らして疑似スナップ
                if (!got)
                {
                    LogLine("[snap] realtime not available -> simulate from odds_last");
                    rows.AddRange(SimulateFromOddsLast(_snapYmd));

                }

                // 3) DBへ反映（odds_min 追記 ＋ odds_last を最新値に更新）
                using (var con = new System.Data.SQLite.SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureRaceSchemaV1(con);
                    EnsureRgsBaseSchema(con);

                    using (var tx = con.BeginTransaction())
                    {
                        int affectedMin = 0;
                        int affectedLast = 0;

                        using (var cmdMin = con.CreateCommand())
                        using (var cmdLast = con.CreateCommand())
                        {
                            cmdMin.Transaction = tx;
                            cmdLast.Transaction = tx;

                            // odds_min: 同一(ts)は重複無視
                            cmdMin.CommandText = @"
INSERT OR IGNORE INTO odds_min(race_key, horse_no, ts, win, place)
VALUES(@rk, @hn, @ts, @w, @p);";
                            var pMrk = cmdMin.CreateParameter(); pMrk.ParameterName = "@rk"; cmdMin.Parameters.Add(pMrk);
                            var pMhn = cmdMin.CreateParameter(); pMhn.ParameterName = "@hn"; cmdMin.Parameters.Add(pMhn);
                            var pMts = cmdMin.CreateParameter(); pMts.ParameterName = "@ts"; cmdMin.Parameters.Add(pMts);
                            var pMw = cmdMin.CreateParameter(); pMw.ParameterName = "@w"; cmdMin.Parameters.Add(pMw);
                            var pMp = cmdMin.CreateParameter(); pMp.ParameterName = "@p"; cmdMin.Parameters.Add(pMp);

                            // odds_last: 置換で常に最新へ
                            cmdLast.CommandText = @"
INSERT OR REPLACE INTO odds_last(race_key, horse_no, ts, win, place)
VALUES(@rk, @hn, @ts, @w, @p);";
                            var pLrk = cmdLast.CreateParameter(); pLrk.ParameterName = "@rk"; cmdLast.Parameters.Add(pLrk);
                            var pLhn = cmdLast.CreateParameter(); pLhn.ParameterName = "@hn"; cmdLast.Parameters.Add(pLhn);
                            var pLts = cmdLast.CreateParameter(); pLts.ParameterName = "@ts"; cmdLast.Parameters.Add(pLts);
                            var pLw = cmdLast.CreateParameter(); pLw.ParameterName = "@w"; cmdLast.Parameters.Add(pLw);
                            var pLp = cmdLast.CreateParameter(); pLp.ParameterName = "@p"; cmdLast.Parameters.Add(pLp);

                            for (int i = 0; i < rows.Count; i++)
                            {
                                var r = rows[i];
                                if (string.IsNullOrEmpty(r.RaceKey) || r.HorseNo <= 0) continue;

                                // odds_min
                                pMrk.Value = r.RaceKey; pMhn.Value = r.HorseNo; pMts.Value = ts;
                                pMw.Value = (object)r.Win ?? DBNull.Value;
                                pMp.Value = (object)r.Place ?? DBNull.Value;
                                affectedMin += cmdMin.ExecuteNonQuery();

                                // odds_last
                                pLrk.Value = r.RaceKey; pLhn.Value = r.HorseNo; pLts.Value = ts;
                                pLw.Value = (object)r.Win ?? DBNull.Value;
                                pLp.Value = (object)r.Place ?? DBNull.Value;
                                affectedLast += cmdLast.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        LogLine("[snap] saved odds_min=" + affectedMin + " / upsert odds_last=" + affectedLast + " @ " + ts);
                    } // ここから即時確認ダイアログ（保存できたか最小確認）
                    using (var cmd2 = con.CreateCommand())
                    {
                        // 1) 今回のスナップ(ts)で保存された odds_min 件数（当日分）
                        cmd2.CommandText = @"
        SELECT COUNT(*) 
        FROM odds_min m 
        JOIN race r ON r.race_key = m.race_key
        WHERE r.ymd = @ymd AND m.ts = @ts;";
                        cmd2.Parameters.AddWithValue("@ymd", _snapYmd);
                        cmd2.Parameters.AddWithValue("@ts", ts);
                        int cMin = Convert.ToInt32(cmd2.ExecuteScalar() ?? 0);

                        // 2) 当日分の odds_last の総行数（馬番×R数の合計の目安）
                        cmd2.Parameters.Clear();
                        cmd2.CommandText = @"
        SELECT COUNT(*) 
        FROM odds_last o
        JOIN race r ON r.race_key = o.race_key
        WHERE r.ymd = @ymd;";
                        cmd2.Parameters.AddWithValue("@ymd", _snapYmd);
                        int cLast = Convert.ToInt32(cmd2.ExecuteScalar() ?? 0);

                        // 3) 当日、odds_last に“何レース”分入っているか（distinct レース数）
                        cmd2.Parameters.Clear();
                        cmd2.CommandText = @"
        SELECT COUNT(DISTINCT r.race_key)
        FROM odds_last o
        JOIN race r ON r.race_key = o.race_key
        WHERE r.ymd = @ymd;";
                        cmd2.Parameters.AddWithValue("@ymd", _snapYmd);
                        int racesWithOdds = Convert.ToInt32(cmd2.ExecuteScalar() ?? 0);

                        System.Windows.Forms.MessageBox.Show(
                            "【odds snapshot 詳細】\n" +
                            $"ymd={_snapYmd}\n" +
                            $"odds_min(ts={ts}) = {cMin}\n" +
                            $"odds_last(当日) 行数 = {cLast}\n" +
                            $"odds_last のレース数 = {racesWithOdds}",
                            "Rgsapp（ダミー確認）");
                    }

                }
            }
            catch (Exception ex)
            {
                LogLine("[snap][ERROR] " + ex);
            }
            finally
            {
                System.Threading.Interlocked.Exchange(ref _snapBusy, 0);
            }
        }

        // === JV-Link: OB31(単複・枠) 当日分の簡易取得（JVRTOpen優先→6引数JVOpenフォールバック） ===
        private bool TryFetchOb31ForDay(string ymd, List<OddsRow> rows)
        {
            try
            {
                var jv = GetJv();

                // 1) 速報（リアルタイム）優先
                int rc;
                try
                {
                    rc = jv.JVRTOpen("0B31", ymd); // 2引数版（ある環境ではこちらが使える）
                }
                catch
                {
                    // 2) フォールバック：6引数版 JVOpen
                    int readCount = 0, downloadCount = 0; string msg;
                    try
                    {
                        rc = jv.JVOpen("0B31", ymd, 0, ref readCount, ref downloadCount, out msg);
                        LogLine("[JV] JVOpen msg=" + msg + " read=" + readCount + " dl=" + downloadCount);
                    }
                    catch
                    {
                        rc = -1;
                    }
                }
                if (rc != 0) { LogLine("[JV] JVRTOpen/JVOpen rc=" + rc); return false; }

                // JVRead(out string, out int, out string)
                string buff; int size; string dataclass;
                var dict = new Dictionary<Tuple<string, int>, Tuple<double?, double?>>(); // (race,horse)->(win,place)

                while (true)
                {
                    int r = jv.JVRead(out buff, out size, out dataclass);
                    if (r == 0) break;            // 終了
                    if (r < 0) { System.Threading.Thread.Sleep(50); continue; } // 待機
                    if (dataclass != "OB") continue;

                    // OB31文字列から race_key を“できるだけ”抽出
                    string raceKey = ExtractRaceKeyFromOB31(buff, ymd);
                    if (string.IsNullOrEmpty(raceKey)) continue;

                    // ざっくり：数値トークンを単勝候補として1番から順に割り振る（本番は仕様に合わせて厳密化してください）
                    var ms = System.Text.RegularExpressions.Regex.Matches(buff, @"\d+(?:\.\d+)?");
                    int hn = 1;
                    for (int i = 0; i < ms.Count && hn <= 18; i++)
                    {
                        double v;
                        if (!double.TryParse(ms[i].Value, out v)) continue;
                        dict[Tuple.Create(raceKey, hn)] = Tuple.Create<double?, double?>(v, null);
                        hn++;
                    }
                }

                try { jv.JVClose(); } catch { }

                foreach (var kv in dict)
                {
                    rows.Add(new OddsRow
                    {
                        RaceKey = kv.Key.Item1,
                        HorseNo = kv.Key.Item2,
                        Win = kv.Value.Item1,
                        Place = kv.Value.Item2
                    });
                }

                LogLine("[JV] OB31 fetched rows=" + rows.Count);
                return rows.Count > 0;
            }
            catch (Exception ex)
            {
                LogLine("[JV][ERROR] " + ex.Message);
                try { GetJv().JVClose(); } catch { }
                return false;
            }
        }

        // 動作確認用フェイルセーフ（odds_last を ±1% 揺らしてスナップ）
        private IEnumerable<OddsRow> SimulateFromOddsLast(string ymd)
        {
            var list = new List<OddsRow>();
            using (var con = new System.Data.SQLite.SQLiteConnection(GetConnString()))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
SELECT race_key, horse_no, win, place
FROM odds_last
WHERE substr(race_key,1,8)=@d;";
                    cmd.Parameters.AddWithValue("@d", ymd);

                    using (var rd = cmd.ExecuteReader())
                    {
                        var rnd = new Random();
                        while (rd.Read())
                        {
                            string rk = rd.GetString(0);
                            int hn = rd.GetInt32(1);
                            double? win = rd.IsDBNull(2) ? (double?)null : rd.GetDouble(2);
                            double? plc = rd.IsDBNull(3) ? (double?)null : rd.GetDouble(3);
                            if (win.HasValue)
                            {
                                // ±1% 揺らす
                                win = Math.Round(win.Value * (1.0 + (rnd.NextDouble() - 0.5) * 0.02), 2);
                            }
                            list.Add(new OddsRow { RaceKey = rk, HorseNo = hn, Win = win, Place = plc });
                        }
                    }
                }
            }
            return list;
        }

        // OB31文字列から race_key(YYYYMMDD + 場(2) + R(2)) を“できるだけ”抜く
        private string ExtractRaceKeyFromOB31(string src, string defaultYmd)
        {
            if (string.IsNullOrEmpty(src)) return null;

            // YYYYMMDD
            var mY = System.Text.RegularExpressions.Regex.Match(src, @"\b(20\d{6})\b");
            string ymd = mY.Success ? mY.Groups[1].Value : defaultYmd;

            // "JJ RR" or "JJRR" + "R" の形（例: 06 11R / 0611R）
            var mCR = System.Text.RegularExpressions.Regex.Match(src, @"\b(?<jyo>\d{2})\s*(?<rr>\d{1,2})R\b");
            if (mCR.Success)
            {
                string jyo = mCR.Groups["jyo"].Value;
                string rr = int.Parse(mCR.Groups["rr"].Value).ToString("00");
                return ymd + jyo + rr;
            }

            // 12連数字があればそのまま race_key とみなす（最終手段）
            var m12 = System.Text.RegularExpressions.Regex.Match(src, @"\b(\d{12})\b");
            if (m12.Success) return m12.Groups[1].Value;

            return null;
        }

        // スナップ集計（当日）: ts ごとの件数を確認するダイアログ
        private void btnOddsSnapDiag_Click(object sender, EventArgs e)
        {
            try
            {
                var picker = this.Controls.Find("dtpYmd", true).FirstOrDefault() as System.Windows.Forms.DateTimePicker;
                string ymd = (picker != null ? picker.Value : DateTime.Today).ToString("yyyyMMdd");

                using (var con = new System.Data.SQLite.SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureRgsBaseSchema(con);

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
SELECT m.ts, COUNT(*) AS cnt
  FROM odds_min m
  JOIN race r ON r.race_key = m.race_key
 WHERE r.ymd=@d
 GROUP BY m.ts
 ORDER BY m.ts DESC;";
                        cmd.Parameters.AddWithValue("@d", ymd);

                        var sb = new System.Text.StringBuilder();
                        int total = 0; int shots = 0;
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                string ts = Convert.ToString(rd["ts"]);
                                int cnt = Convert.ToInt32(rd["cnt"]);
                                total += cnt; shots++;
                                sb.AppendLine(ts + "  : " + cnt + "件");
                            }
                        }

                        System.Windows.Forms.MessageBox.Show(
                            "【odds_min スナップ集計（当日）】\n" +
                            "対象日: " + ymd + "\n" +
                            "スナップ回数: " + shots + "\n" +
                            "合計行数: " + total + "\n\n" +
                            sb.ToString(), "Rgsapp（ダイアログ）");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.ToString(), "SnapDiag ERROR");
                LogLine("[SnapDiag][ERROR] " + ex);
            }
        }

        // スナップ内部で使う小さなDTO
        private class OddsRow
        {
            public string RaceKey;
            public int HorseNo;
            public double? Win;
            public double? Place;
        }

        // JRDBのベースフォルダ（kv.jrdb_dir があれば優先。無ければ app\JRDB を返す）
        private string GetJrdbDir()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string fallback = System.IO.Path.Combine(baseDir, "JRDB");
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        EnsureKv(con);
                        cmd.CommandText = "SELECT val FROM kv WHERE key='jrdb_dir' LIMIT 1;";
                        var v = cmd.ExecuteScalar();
                        string path = (v == null || v == DBNull.Value) ? "" : Convert.ToString(v);
                        if (string.IsNullOrWhiteSpace(path)) return fallback;
                        return System.IO.Directory.Exists(path) ? path : fallback;
                    }
                }
            }
            catch { return fallback; }
        }

        // [ボタン] 出走→馬IDひも付け
        // 出走→馬IDひも付け（JRDB KYI を読み entry_map をUPSERT）
        private void btnBuildEntryMap_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureRaceSchemaV1(con); // race テーブルの存在は確保しておく

                    var r = Rgsapp.Data.DataAccessEntryMap.BuildEntryMapFromKYI(con, ymd, msg => Log(msg));
                    MessageBox.Show(
                        "【entry_map 作成 完了】\n" +
                        $"対象日: {ymd}\n" +
                        $"R数: {r.races}\n" +
                        $"新規: {r.mapped} / 更新: {r.updated} / スキップ: {r.skipped}",
                        "出走→馬IDひも付け", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                Log("[entry_map] " + ex);
                MessageBox.Show("entry_map作成でエラー: " + ex.Message);
            }
        }

        // === JRDB KYIファイル存在チェック（Form1.cs 内） ===


        private void btnCheckJRDB_Click(object sender, EventArgs e)
        {
            try
            {
                string ymd = GetTargetYmd(); // 既存の日付ピッカーを利用
                var hits = FindJrdbKyiFiles(ymd);

                if (hits.Count > 0)
                {
                    // 上位を表示（長すぎるパスは折り返し）
                    var preview = string.Join("\n", hits.Count > 10 ? hits.GetRange(0, 10) : hits);
                    MessageBox.Show(
                        $"[JRDB KYI 検索結果]\n対象日: {ymd}\nヒット: {hits.Count} 件\n\n--- サンプル ---\n{preview}",
                        "JRDBファイル確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // 無かったら、ユーザーに場所を聞いて再検索
                    using (var fbd = new FolderBrowserDialog())
                    {
                        fbd.Description = "JRDBのCSV（KYI）がありそうなフォルダを選んでください。";
                        if (fbd.ShowDialog(this) == DialogResult.OK)
                        {
                            var re = FindJrdbKyiFiles(ymd, fbd.SelectedPath);
                            var msg = re.Count > 0
                                ? $"選択フォルダで {re.Count} 件見つかりました。\n\n{string.Join("\n", re)}"
                                : "選択フォルダにも見つかりませんでした。";
                            MessageBox.Show(msg, "JRDBファイル確認", MessageBoxButtons.OK,
                                re.Count > 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                        }
                        else
                        {
                            MessageBox.Show("キャンセルされました。", "JRDBファイル確認");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log("[CheckJRDB] " + ex);
                MessageBox.Show("JRDBファイル確認でエラー: " + ex.Message);
            }
        }

        /// <summary>
        /// 指定日(YYYYMMDD)の KYI CSV を探す。baseDir を省略すると
        /// アプリのベースフォルダ（＋よくあるサブフォルダ）を自動スキャン。
        /// </summary>
        private List<string> FindJrdbKyiFiles(string ymd, string baseDir = null)
        {
            var results = new List<string>();
            try
            {
                string app = AppDomain.CurrentDomain.BaseDirectory; // アプリのベースパス
                var roots = new List<string>();

                if (!string.IsNullOrEmpty(baseDir) && Directory.Exists(baseDir))
                {
                    roots.Add(baseDir);
                }
                else
                {
                    // よくある置き場所（必要に応じて追加OK）
                    roots.Add(app);
                    roots.Add(Path.Combine(app, "jrdb"));
                    roots.Add(Path.Combine(app, "data"));
                    roots.Add(Path.Combine(app, "data", "jrdb"));
                    roots.Add(Path.Combine(app, "import"));
                }

                // 例: *KYI*20250817*.csv （大文字小文字は区別しない想定）
                string pattern = "*KYI*" + ymd + "*.csv";

                foreach (var r in roots)
                {
                    if (!Directory.Exists(r)) continue;

                    // サブフォルダも含めて探索（重複は弾く）
                    IEnumerable<string> files = Enumerable.Empty<string>();
                    try
                    {
                        files = Directory.EnumerateFiles(r, pattern, SearchOption.AllDirectories);
                    }
                    catch { /* 権限などで読めないフォルダはスキップ */ }

                    foreach (var f in files)
                    {
                        if (!results.Contains(f, StringComparer.OrdinalIgnoreCase))
                            results.Add(f);
                    }
                }
            }
            catch { /* まとめて上位で報告 */ }

            // パスの短い順で揃えると見やすい
            results.Sort((a, b) => a.Length.CompareTo(b.Length));
            return results;
        }


        // ← Form1 クラスの最後のほう（他のボタンクリックと同じ並び）に追加
        private void btnLoadFactorPack_Click(object sender, EventArgs e)
        {
            try
            {
                // DBへのパスはアプリ配下固定（仕様どおり）
                var dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jvd_empty.db");
                using (var con = new System.Data.SQLite.SQLiteConnection($"Data Source={dbPath}"))
                {
                    con.Open();

                    // packs/latest を堅牢に探索
                    var (found, probed) = ResolvePackDir();
                    if (found == null)
                    {
                        MessageBox.Show(
                            "パックフォルダが見つかりません。\n" +
                            "次の候補を探しましたが存在しませんでした。\n\n" +
                            string.Join("\n", probed),
                            "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    var res = Rgsapp.Data.DataAccessFactors.LoadFactorPack(con, found, s => System.Diagnostics.Debug.WriteLine(s));

                    MessageBox.Show(
                        "[factor_pack 取込 完了]\n" +
                        $"years: {res.Years}\n" +
                        $"odds: {res.Odds}\n" +
                        $"profiles: {res.Profiles}\n" +
                        $"values: {res.Values}\n" +
                        $"ver: {res.VersionUsed}",
                        "ファクター読込", MessageBoxButtons.OK, MessageBoxIcon.Information
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        } /// <summary>
          /// 実行環境の違い（bin\Debug など）に影響されない packs\latest の探索。
          /// 見つかったパスと、探索に使った候補一覧を返す。
          /// </summary>
        private (string found, string[] probed) ResolvePackDir()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            // 探索候補（上から順に優先）
            var candidates = GetPackDirCandidates(baseDir);

            foreach (var d in candidates)
            {
                try
                {
                    if (System.IO.Directory.Exists(d)) return (d, candidates);
                }
                catch { /* 無視 */ }
            }
            return (null, candidates);
        }

        private string[] GetPackDirCandidates(string baseDir)
        {
            // bin\*\* 直下、プロジェクトルート想定、既定の C:\Rgsapp\packs\latest の3系統
            return new[]
            {
        System.IO.Path.Combine(baseDir, "packs", "latest"),
        System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, "..","..","..","packs","latest")),
        @"C:\Rgsapp\packs\latest"
    };
        }

        // RGS計算（Step16本体呼び出し）
        // RGS計算（改良版：事前チェック＋器の自動生成＋エラーメッセージ改善）
        // RGS計算（改良版：列存在チェックを“候補のどれか1つ”に緩和）
        private void btnCalcRGS_Click(object sender, EventArgs e)
        {
            string ymd = GetTargetYmd();
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    EnsureRgsBaseSchema(con);   // scores/weight系などの器
                    EnsureKvUnified(con);       // kv を key/val に統一

                    // --- 事前チェック：odds_last の必須列 ---
                    if (!TableExists(con, "odds_last"))
                    {
                        MessageBox.Show("RGS計算でエラーが発生しました。\nodds_last テーブルが見つかりません。",
                            "RGS ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    var cols = GetColumns(con, "odds_last");
                    var missKey = new List<string>();
                    foreach (var req in new[] { "race_key", "horse_no" })
                        if (!cols.Contains(req)) missKey.Add(req);
                    if (missKey.Count > 0)
                    {
                        MessageBox.Show("RGS計算でエラーが発生しました。\n" +
                                        "odds_last の必要列が見つかりません（" + string.Join("/", missKey) + "）。",
                                        "RGS ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    // 単勝オッズ列は候補のどれか1つあればOK（Engine側で自動選択）
                    string[] winCandidates = { "win", "odds_win", "win_odds", "tan_odds", "odds_tan", "odds" };
                    bool anyWin = false;
                    foreach (var c in winCandidates) if (cols.Contains(c)) { anyWin = true; break; }
                    if (!anyWin)
                    {
                        MessageBox.Show("RGS計算でエラーが発生しました。\n" +
                                        "odds_last に単勝オッズ系の列が見つかりません。\n" +
                                        "候補: win / odds_win / win_odds / tan_odds / odds_tan / odds",
                                        "RGS ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    // --- scores の器を用意（entry_map優先→odds_lastフォールバック） ---
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
INSERT OR IGNORE INTO scores(entry_key, race_key, horse_no)
SELECT entry_key, race_key, horse_no
  FROM entry_map
 WHERE substr(race_key,1,8)=@d;";
                        cmd.Parameters.AddWithValue("@d", ymd);
                        int n1 = cmd.ExecuteNonQuery();

                        if (n1 == 0) // entry_map が無い/空 → odds_last から作る
                        {
                            cmd.Parameters.Clear();
                            cmd.CommandText = @"
INSERT OR IGNORE INTO scores(entry_key, race_key, horse_no)
SELECT o.race_key || printf('%02d', o.horse_no), o.race_key, o.horse_no
  FROM odds_last o
  JOIN race r ON r.race_key=o.race_key
 WHERE r.ymd=@d;";
                            cmd.Parameters.AddWithValue("@d", ymd);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // --- RGS本計算（Engine） ---
                    var dt = DateTime.ParseExact(ymd, "yyyyMMdd", null);
                    int n = Rgsapp.Engine.RgsEngine.CalcAndUpsertRgs(con, dt);
                    Log($"[RGS計算] ymd={ymd} upsert={n}");
                }

                MessageBox.Show($"RGS計算が完了しました。\n対象日: {ymd}", "RGS計算",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("[RGS計算] 例外: " + ex);
                MessageBox.Show("RGS計算でエラー: " + ex.Message, "RGS計算",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }




        // 既に AppendLog がある場合、このメソッドは重複しないよう注意
        private void AppendLog(string msg)
        {
            try
            {
                var tb = this.Controls.Find("txtLog", true).FirstOrDefault() as TextBox;
                if (tb != null)
                {
                    if (tb.TextLength > 0) tb.AppendText(Environment.NewLine);
                    tb.AppendText(DateTime.Now.ToString("HH:mm:ss ") + msg);
                }
                else
                {
                    Debug.WriteLine(msg);
                }
            }
            catch
            {
                Debug.WriteLine(msg);
            }
        }
        private string GetFactorVerFromKv(SQLiteConnection con)
        {
            // kv(k/v) と kv(key/value) の両方に対応
            string[] keyCandidates = { "k", "key" };
            string[] valCandidates = { "v", "value" };

            // PRAGMAで列名を取得
            var cols = new System.Collections.Generic.HashSet<string>();
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info('kv');";
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) cols.Add(r["name"].ToString().ToLowerInvariant());
            }

            string keyCol = keyCandidates.FirstOrDefault(c => cols.Contains(c));
            string valCol = valCandidates.FirstOrDefault(c => cols.Contains(c));

            // kvが無い or 列が見つからない → 作成（k/v）
            if (cols.Count == 0 || keyCol == null || valCol == null)
            {
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "CREATE TABLE IF NOT EXISTS kv(k TEXT PRIMARY KEY, v TEXT);";
                    cmd.ExecuteNonQuery();
                }
                keyCol = "k"; valCol = "v";
            }

            // 取得
            string ver = null;
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = $"SELECT {valCol} FROM kv WHERE {keyCol}='factor_ver' LIMIT 1;";
                var obj = cmd.ExecuteScalar();
                if (obj != null && !(obj is DBNull))
                {
                    var s = obj.ToString();
                    if (!string.IsNullOrWhiteSpace(s)) ver = s;
                }
            }

            if (string.IsNullOrWhiteSpace(ver)) ver = "base-1.0";

            // 保守：UPSERTで保存
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = $@"
INSERT INTO kv({keyCol}, {valCol}) VALUES('factor_ver', @v)
ON CONFLICT({keyCol}) DO UPDATE SET {valCol}=excluded.{valCol};";
                cmd.Parameters.AddWithValue("@v", ver);
                cmd.ExecuteNonQuery();
            }
            return ver;
        }


        private void NormalizeKvSchema(SQLiteConnection con)
        {
            // kv が無ければ標準スキーマで作成
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='kv';";
                var exists = cmd.ExecuteScalar() as string;
                if (string.IsNullOrEmpty(exists))
                {
                    using (var c2 = con.CreateCommand())
                    {
                        c2.CommandText = "CREATE TABLE kv(k TEXT PRIMARY KEY, v TEXT);";
                        c2.ExecuteNonQuery();
                    }
                    return;
                }
            }

            // 列名を確認
            var cols = new System.Collections.Generic.List<string>();
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info('kv');";
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) cols.Add(r["name"].ToString().ToLowerInvariant());
            }

            bool hasK = cols.Contains("k");
            bool hasV = cols.Contains("v");
            bool hasKey = cols.Contains("key");
            bool hasValue = cols.Contains("value");

            // 既に k/v なら何もしない
            if (hasK && hasV) return;

            // key/value → k/v に安全移行（SQLiteバージョン非依存）
            if (hasKey && hasValue)
            {
                using (var tx = con.BeginTransaction())
                {
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS kv2(k TEXT PRIMARY KEY, v TEXT);
INSERT INTO kv2(k, v) SELECT key, value FROM kv;
DROP TABLE kv;
ALTER TABLE kv2 RENAME TO kv;";
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
                return;
            }

            // どちらでもない壊れた状態 → 作り直し（影響最小限）
            using (var tx = con.BeginTransaction())
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS kv2(k TEXT PRIMARY KEY, v TEXT);
INSERT OR IGNORE INTO kv2(k, v) VALUES('factor_ver','base-1.0');
DROP TABLE kv;
ALTER TABLE kv2 RENAME TO kv;";
                cmd.ExecuteNonQuery();
                tx.Commit();
            }
        }
        private static bool TableExists(SQLiteConnection con, string name)
        {
            using (var c = con.CreateCommand())
            {
                c.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name=@n;";
                c.Parameters.AddWithValue("@n", name);
                return c.ExecuteScalar() != null;
            }
        }

        private static HashSet<string> GetColumns(SQLiteConnection con, string table)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var c = con.CreateCommand())
            {
                c.CommandText = "PRAGMA table_info(" + table + ");";
                using (var r = c.ExecuteReader())
                    while (r.Read()) set.Add(Convert.ToString(r["name"]));
            }
            return set;
        }


        private string GetActiveVerFromKv()
        {
            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "CREATE TABLE IF NOT EXISTS kv(key TEXT PRIMARY KEY, val TEXT);";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "SELECT val FROM kv WHERE key='active_ver' LIMIT 1;";
                    var v = cmd.ExecuteScalar();
                    var s = (v == null || v == DBNull.Value) ? "" : v.ToString();
                    return string.IsNullOrWhiteSpace(s) ? "default" : s.Trim();
                }
            }
        }

        // kv.active_ver を書く（空や空白は "default" に正規化）
        private void SetActiveVerToKv(string ver)
        {
            if (string.IsNullOrWhiteSpace(ver)) ver = "default";
            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "CREATE TABLE IF NOT EXISTS kv(key TEXT PRIMARY KEY, val TEXT);";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "INSERT OR REPLACE INTO kv(key, val) VALUES('active_ver', @v);";
                    cmd.Parameters.AddWithValue("@v", ver);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // scores から ver 候補を集める（無くても "default", "dummy-1.0" を補完）
        private List<string> LoadPackVerCandidates()
        {
            var list = new List<string>();
            try
            {
                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = "SELECT DISTINCT ver FROM scores WHERE ver IS NOT NULL AND ver<>'' ORDER BY ver DESC;";
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                                list.Add(Convert.ToString(rd["ver"]));
                        }
                    }
                }
            }
            catch
            {
                // 初回など scores 未作成でもOK。補完で埋めるので黙って続行。
            }

            if (!list.Contains("default")) list.Add("default");
            if (!list.Contains("dummy-1.0")) list.Add("dummy-1.0");
            return list.Distinct(StringComparer.Ordinal).ToList();
        }

        // 画面上の表示（ラベル/コンボ）を最新化
        private void RefreshPackVerUi()
        {
            var cur = GetActiveVerFromKv();

            if (lblPackVer != null)
                lblPackVer.Text = "使用ver：" + cur;

            if (cboPackVer != null)
            {
                var items = LoadPackVerCandidates();
                cboPackVer.Items.Clear();
                cboPackVer.Items.AddRange(items.Cast<object>().ToArray());

                // 現在値を選択状態に（候補に無い値なら Text だけ合わせる）
                int idx = items.FindIndex(x => string.Equals(x, cur, StringComparison.Ordinal));
                if (idx >= 0) cboPackVer.SelectedIndex = idx;
                else cboPackVer.Text = cur;
            }
        }

        // 開いている RaceListForm すべてへ ver 変更を反映
        private void ApplyActiveVerToOpenWindows(string ver)
        {
            foreach (Form f in Application.OpenForms)
            {
                var r = f as Rgsapp.RaceListForm;
                if (r != null)
                {
                    r.ApplyActiveVer(ver);
                }
            }
        }

        // --- Step19: Premium フラグ（ボタン表示はテキスト解析に依存しない）---
        private const string KV_PREMIUM = "premium_enabled";

        private bool GetKvBool(string key, bool def = false)
        {
            string cs = BuildConnStringFromExistingGetDbPath();
            using (var con = new System.Data.SQLite.SQLiteConnection(cs))
            {
                con.Open();
                PackVerEnsureKvSchema(con);
                var s = PackVerKvGet(con, key, def ? "1" : "0");
                // true 系の文字を幅広く許可
                return s == "1" ||
                       s.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                       s.Equals("on", StringComparison.OrdinalIgnoreCase) ||
                       s.Equals("yes", StringComparison.OrdinalIgnoreCase);
            }
        }

        private void SetKvBool(string key, bool val)
        {
            string cs = BuildConnStringFromExistingGetDbPath();
            using (var con = new System.Data.SQLite.SQLiteConnection(cs))
            {
                con.Open();
                PackVerEnsureKvSchema(con);
                PackVerKvSet(con, key, val ? "1" : "0");
            }
        }

        // ボタンの見た目だけを更新（Text の初期値が何でも成立）
        private void UpdatePremiumButtonText()
        {
            bool on = GetKvBool(KV_PREMIUM, false);
            if (btnPremium != null)
                btnPremium.Text = $"Premium:{(on ? "ON" : "OFF")}";
        }

        // クリックでトグル（Text を読まず、DB の値だけを見て反転）
        private void btnPremium_Click(object sender, EventArgs e)
        {
            bool now = GetKvBool(KV_PREMIUM, false);
            SetKvBool(KV_PREMIUM, !now);
            UpdatePremiumButtonText();
            MessageBox.Show($"Premiumを{(!now ? "ON" : "OFF")}にしました。", "Step19",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }


        private void LoadFactorsIntoCombo(ComboBox cbo)
        {
            if (cbo == null) return;

            _factors.Clear();

            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureFactorTables(con); // ★ 先に列を揃える（重要）

                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
SELECT
  code,
  COALESCE(NULLIF(TRIM(name),''), code) AS disp,
  sql
FROM factor_profiles
WHERE IFNULL(enabled,1) = 1
ORDER BY disp;";

                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            var code = Convert.ToString(rd["code"]);
                            var disp = Convert.ToString(rd["disp"]);
                            var sql = Convert.ToString(rd["sql"]);
                            _factors.Add(new FactorItem { Code = code, Display = disp, Sql = sql });
                        }
                    }
                }
            }

            // コンボに反映（データバインドの方が簡単＆安全）
            cbo.DataSource = null; // いったん外してから
            cbo.DisplayMember = "Display";
            cbo.ValueMember = "Code";
            cbo.DataSource = _factors.ToList(); // ToList()で固定化
            if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }



        // ★貼り付け④：factor_values を用意（無ければ作る）
        // factor_profiles / factor_values を用意（なければ作る＆古い形なら移行）
        private void EnsureFactorTables(SQLiteConnection con)
        {
            using (var cmd = con.CreateCommand())
            {
                // --- factor_profiles ---
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS factor_profiles(
  code TEXT PRIMARY KEY,
  name TEXT,
  sql  TEXT,
  note TEXT,
  enabled INTEGER DEFAULT 1,
  created_at TEXT,
  updated_at TEXT
);";
                cmd.ExecuteNonQuery();

                // 足りない列は追加（古いDB向け）
                HashSet<string> GetCols(string tbl)
                {
                    var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (var c = con.CreateCommand())
                    {
                        c.CommandText = "PRAGMA table_info(" + tbl + ");";
                        using (var r = c.ExecuteReader())
                            while (r.Read()) set.Add(Convert.ToString(r["name"]));
                    }
                    return set;
                }
                void AddColIfMissing(string tbl, string name, string ddl)
                {
                    var cols = GetCols(tbl);
                    if (cols.Contains(name)) return;
                    using (var a = con.CreateCommand())
                    {
                        a.CommandText = $"ALTER TABLE {tbl} ADD COLUMN {name} {ddl};";
                        a.ExecuteNonQuery();
                    }
                }

                AddColIfMissing("factor_profiles", "name", "TEXT");
                AddColIfMissing("factor_profiles", "sql", "TEXT");
                AddColIfMissing("factor_profiles", "note", "TEXT");
                AddColIfMissing("factor_profiles", "enabled", "INTEGER DEFAULT 1");
                AddColIfMissing("factor_profiles", "created_at", "TEXT");
                AddColIfMissing("factor_profiles", "updated_at", "TEXT");

                // --- factor_values ---
                // 目標スキーマ：
                // (entry_key TEXT, factor_code TEXT, ver TEXT, ts TEXT, val REAL,
                //  PRIMARY KEY(entry_key, factor_code, ver, ts))
                cmd.CommandText =
                    "SELECT name FROM sqlite_master WHERE type='table' AND name='factor_values';";
                var exists = cmd.ExecuteScalar() != null;

                if (!exists)
                {
                    cmd.CommandText = @"
CREATE TABLE factor_values(
  entry_key   TEXT NOT NULL,
  factor_code TEXT NOT NULL,
  ver         TEXT NOT NULL,
  ts          TEXT NOT NULL,
  val         REAL,
  PRIMARY KEY(entry_key, factor_code, ver, ts)
);";
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    var cols = GetCols("factor_values");
                    bool needRebuild =
                        !cols.Contains("ts") || !cols.Contains("ver"); // 古い形（ts無し 等）

                    if (needRebuild)
                    {
                        using (var tx = con.BeginTransaction())
                        using (var m = con.CreateCommand())
                        {
                            m.Transaction = tx;

                            m.CommandText = @"
CREATE TABLE factor_values_new(
  entry_key   TEXT NOT NULL,
  factor_code TEXT NOT NULL,
  ver         TEXT NOT NULL,
  ts          TEXT NOT NULL,
  val         REAL,
  PRIMARY KEY(entry_key, factor_code, ver, ts)
);";
                            m.ExecuteNonQuery();

                            // 旧テーブルに ts が無い場合は空文字で埋める
                            string sel = (cols.Contains("ver") && cols.Contains("val"))
                                ? "entry_key, factor_code, ver, '' AS ts, val"
                                : "entry_key, factor_code, '' AS ver, '' AS ts, val";

                            m.CommandText =
                                "INSERT INTO factor_values_new(entry_key, factor_code, ver, ts, val) " +
                                "SELECT " + sel + " FROM factor_values;";
                            try { m.ExecuteNonQuery(); } catch { /* 旧テーブルが空でもOK */ }

                            m.CommandText = "DROP TABLE factor_values;";
                            m.ExecuteNonQuery();

                            m.CommandText = "ALTER TABLE factor_values_new RENAME TO factor_values;";
                            m.ExecuteNonQuery();

                            tx.Commit();
                        }
                    }
                }
            }
        }



        // ★貼り付け④：選択ファクターを実行し、factor_valuesへUPSERT（当日分）
        // 当日の選択ファクターを実行 → factor_values に UPSERT
        private (int rows, int upserts, string ver, string ts) RunFactorAndUpsertToday()
        {
            // UI から選択
            var cbo = FindByNameDeep(this, "cboFactor") as ComboBox;
            var item = (cbo?.SelectedItem as FactorItem);
            if (item == null || string.IsNullOrWhiteSpace(item.Sql))
                return (0, 0, "", "");

            string code = item.Code;                  // 例: "test_1_0"
            string ymd = GetTargetYmd();             // 例: "20250817"
            string ver = "pro-" + DateTime.Now.ToString("yyyyMMdd");
            string ts = DateTime.Now.ToString("yyyyMMddHHmmss");

            int rows = 0;
            int upserts = 0;

            using (var con = new SQLiteConnection(GetConnString()))
            {
                con.Open();
                EnsureFactorTables(con);              // factor_profiles/factor_values 等の存在確認

                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;

                    // ---- ① プレビュー件数/サンプル（CTEで包む） ----
                    cmd.Parameters.Clear();
                    cmd.CommandText = @"
WITH src AS (
    " + item.Sql + @"
)
SELECT COUNT(*) FROM src;";
                    cmd.Parameters.AddWithValue("@ymd", ymd);
                    rows = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);

                    // ---- ② UPSERT（CTEで包む） ----
                    cmd.Parameters.Clear();
                    cmd.CommandText = @"
WITH src AS (
    " + item.Sql + @"
)
INSERT OR REPLACE INTO factor_values(entry_key, factor_code, ver, ts, val)
SELECT src.entry_key, @code, @ver, @ts, src.val
FROM src;";
                    cmd.Parameters.AddWithValue("@code", code);
                    cmd.Parameters.AddWithValue("@ver", ver);
                    cmd.Parameters.AddWithValue("@ts", ts);
                    cmd.Parameters.AddWithValue("@ymd", ymd);

                    upserts = cmd.ExecuteNonQuery();

                    tx.Commit();
                }
            }

            return (rows, upserts, ver, ts);
        }

        // ★貼り付け⑤：プレビュー用の簡易ウィンドウ（任意）
        private void ShowRowsPreview(string title, IEnumerable<(string ek, double val)> rows, int limit = 50)
        {
            var form = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, Width = 620, Height = 480 };
            var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false };
            form.Controls.Add(grid);

            var dt = new System.Data.DataTable();
            dt.Columns.Add("entry_key");
            dt.Columns.Add("val", typeof(double));

            int c = 0;
            foreach (var r in rows)
            {
                dt.Rows.Add(r.ek, r.val);
                c++;
                if (c >= limit) break;
            }
            grid.DataSource = dt;
            grid.RowHeadersVisible = false;           // ← 左の行ヘッダーを非表示
            grid.AllowUserToAddRows = false;          // 既に設定済みでもOK（最下の空行を出さない）
            grid.ReadOnly = true;                     // 任意
            grid.Dock = DockStyle.Fill;               // 画面いっぱいに広げる（余白対策）
            grid.Margin = new Padding(0);             // 余白0

            form.ShowDialog(this);
        }

        // ★貼り付け⑤：ボタンクリック本体（Designer の Click に割当）
        private void btnRunFactor_Click(object sender, EventArgs e)
        {
            try
            {
                // 実行＆UPSERT
                var result = RunFactorAndUpsertToday();
                // 追加で軽いプレビューを見せたい場合：直近を少しだけ読む
                var preview = new List<(string ek, double val)>();

                using (var con = new SQLiteConnection(GetConnString()))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
SELECT entry_key, val
  FROM factor_values
 WHERE ver=@v AND ts=@t
 ORDER BY entry_key
 LIMIT 100;";
                        cmd.Parameters.AddWithValue("@v", result.ver);
                        cmd.Parameters.AddWithValue("@t", result.ts);
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                preview.Add((Convert.ToString(rd["entry_key"]),
                                             rd["val"] is DBNull ? 0.0 : Convert.ToDouble(rd["val"])));
                            }
                        }
                    }
                }

                // 結果ダイアログ
                MessageBox.Show(
                    "【ファクター実行 完了】\n" +
                    $"対象日(@ymd) : {GetTargetYmd()}\n" +
                    $"選択ver/ts   : {result.ver} / {result.ts}\n" +
                    $"SQLの行数    : {result.rows:N0} 行\n" +
                    $"UPSERT件数   : {result.upserts:N0} 行（factor_values）\n\n" +
                    "※この保存値は、あとで scores 合成（Step24）に使えます。",
                    "ファクター実行", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // 任意の簡易プレビュー（上位だけポップアップ）
                if (preview.Count > 0)
                    ShowRowsPreview("保存した factor_values の先頭（抜粋）", preview, 50);
            }
            catch (Exception ex)
            {
                MessageBox.Show("ファクター実行でエラー: " + ex.Message, "ファクター実行", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // factor_profiles の列を点検し、無ければ追加する
        private static void EnsureFactorProfilesSchema(SQLiteConnection con)
        {
            using (var c = con.CreateCommand())
            {
                // テーブルが無ければ作成
                c.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='factor_profiles';";
                var exists = c.ExecuteScalar() != null;
                if (!exists)
                {
                    c.CommandText = @"
CREATE TABLE factor_profiles(
  code       TEXT PRIMARY KEY,
  name       TEXT,
  sql        TEXT,
  note       TEXT,
  enabled    INTEGER DEFAULT 1,
  created_at TEXT,
  updated_at TEXT
);";
                    c.ExecuteNonQuery();
                    return;
                }

                // ある場合は不足列だけ追加
                var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                c.CommandText = "PRAGMA table_info(factor_profiles);";
                using (var r = c.ExecuteReader())
                    while (r.Read()) cols.Add(Convert.ToString(r["name"]));

                void AddCol(string def)
                {
                    c.CommandText = "ALTER TABLE factor_profiles ADD COLUMN " + def + ";";
                    c.ExecuteNonQuery();
                }

                if (!cols.Contains("enabled")) AddCol("enabled INTEGER DEFAULT 1");
                if (!cols.Contains("created_at")) AddCol("created_at TEXT");
                if (!cols.Contains("updated_at")) AddCol("updated_at TEXT");
            }
        }

        private string DbPath() => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jvd_empty.db");
        private string Cs() => $"Data Source={DbPath()};Version=3;Cache=Shared;Journal Mode=WAL;Synchronous=NORMAL;";


        #region PRAGMA 支援
        private DataTable PragmaTableInfo(SQLiteConnection con, string table)
        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = $"PRAGMA table_info({table});"; // 公式PRAGMA仕様
                using (var da = new SQLiteDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        private bool TableHasColumn(SQLiteConnection con, string table, string column)
        {
            var dt = PragmaTableInfo(con, table);
            return dt.AsEnumerable().Any(r => string.Equals(r["name"]?.ToString(), column, StringComparison.OrdinalIgnoreCase));
        }

        // kvは key/val 優先、なければ k/v
        private (string keyCol, string valCol) ResolveKvColumns(SQLiteConnection con)
        {
            bool hasKey = TableHasColumn(con, "kv", "key");
            bool hasVal = TableHasColumn(con, "kv", "val");
            if (hasKey && hasVal) return ("key", "val");

            bool hasK = TableHasColumn(con, "kv", "k");
            bool hasV = TableHasColumn(con, "kv", "v");
            if (hasK && hasV) return ("k", "v");

            throw new InvalidOperationException("kv テーブルに key/val も k/v も見つかりません。");
        }

        // scores が entry_key 単独PK かどうかを判定（複数ver可否の判断）

        #endregion

        #region 画面更新

        // =================== [Step24 競合回避ユーティリティ群 - _S24 固有名] ===================

        // ログ（Step24専用）
        private void AppendLog_S24(string msg)
        {
            try
            {
                var tb = this.Controls.Find("txtLog", true).FirstOrDefault() as TextBox;
                var line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                if (tb != null) tb.AppendText(line + Environment.NewLine);
                else System.Diagnostics.Debug.WriteLine(line);
            }
            catch { }
        }

        // 接続文字列（Step24専用）
        private string GetConnString_S24()
        {
            var dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jvd_empty.db");
            // BusyTimeout を付与（ロック回避）
            return $"Data Source={dbPath};Version=3;Cache=Shared;Journal Mode=WAL;Synchronous=NORMAL;BusyTimeout=5000;";
        }

        // SQLite 接続（Busy時リトライ）Step24専用
        private SQLiteConnection OpenConnectionWithRetry_S24()
        {
            var cs = GetConnString_S24();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int delay = 50;
            while (true)
            {
                try
                {
                    var con = new SQLiteConnection(cs);
                    con.Open();
                    return con;
                }
                catch (SQLiteException ex)
                {
                    var msg = ex.Message ?? "";
                    if ((ex.ErrorCode == (int)SQLiteErrorCode.Busy || msg.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0)
                        && sw.Elapsed.TotalSeconds <= 5.0)
                    {
                        System.Threading.Thread.Sleep(delay);
                        delay = Math.Min(400, delay * 2);
                        continue;
                    }
                    throw;
                }
            }
        }

        // 「使用ver:」ラベル更新（Step24専用）
        private void LoadUsingVerToLabel_S24()
        {
            try
            {
                using (var con = OpenConnectionWithRetry_S24())
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "SELECT val FROM kv WHERE key='scores_current_ver' ORDER BY rowid DESC LIMIT 1;";
                    var ver = Convert.ToString(cmd.ExecuteScalar());
                    if (string.IsNullOrEmpty(ver)) ver = "(未設定)";
                    var lbl = this.Controls.Find("lblUsingVer", true).FirstOrDefault() as Label;
                    if (lbl != null) lbl.Text = "使用ver: " + ver;
                    AppendLog_S24("使用ver 表示更新 -> " + ver);
                }
            }
            catch (Exception ex)
            {
                AppendLog_S24("使用ver 表示更新に失敗: " + ex.Message);
            }
        }

        // 画面のグリッドを“更新要求”（存在しなければ何もしない）
        private void RebindGrids_S24()
        {
            Action<string> refresh = name =>
            {
                var g = this.Controls.Find(name, true).FirstOrDefault() as DataGridView;
                if (g == null) return;
                var bs = g.DataSource as BindingSource;
                if (bs != null) bs.ResetBindings(false);
                g.Invalidate();
                g.Refresh();
            };
            refresh("dgvRace");
            refresh("dgvRaces");
            refresh("dgvRaceList");
            refresh("dgvEntries");
            refresh("dgvFactorMix");
        }

        // FactorMixグリッド読み取り（Step24専用）
        private sealed class FactorMixRow_S24
        {
            public string FactorCode;
            public bool UseRgs;
            public double WeightRgs;
            public bool UseAas;
            public double WeightAas;
        }

        private List<FactorMixRow_S24> GetFactorMixSelection_S24()
        {
            var list = new List<FactorMixRow_S24>();
            var dgv = this.Controls.Find("dgvFactorMix", true).FirstOrDefault() as DataGridView;
            if (dgv == null || dgv.Rows.Count == 0)
            {
                AppendLog_S24("dgvFactorMix が見つからない or 空 → 暫定MVPモード（全factorを重み=1でRGS/AAS加算）");
                return list; // 空＝暫定モード
            }

            foreach (DataGridViewRow r in dgv.Rows)
            {
                if (r.IsNewRow) continue;
                string code = Convert.ToString(r.Cells["FactorCode"] == null ? "" : r.Cells["FactorCode"].Value);
                if (string.IsNullOrWhiteSpace(code)) continue;

                bool useR = false, useA = false;
                double wR = 1.0, wA = 1.0;

                if (r.Cells["UseRGS"] != null && r.Cells["UseRGS"].Value is bool b1) useR = b1;
                if (r.Cells["UseAAS"] != null && r.Cells["UseAAS"].Value is bool b2) useA = b2;
                double tmp;
                if (r.Cells["WeightRGS"] != null && double.TryParse(Convert.ToString(r.Cells["WeightRGS"].Value), out tmp)) wR = tmp;
                if (r.Cells["WeightAAS"] != null && double.TryParse(Convert.ToString(r.Cells["WeightAAS"].Value), out tmp)) wA = tmp;

                list.Add(new FactorMixRow_S24
                {
                    FactorCode = code.Trim(),
                    UseRgs = useR,
                    WeightRgs = wR,
                    UseAas = useA,
                    WeightAas = wA
                });
            }
            return list;
        }

        // 小数第2位に四捨五入（銀行丸め回避）
        private static double R2_S24(double v)
        {
            return Math.Round(v, 2, MidpointRounding.AwayFromZero);
        }

        // entry_key → race_key(12桁) と 馬番(2桁) を切り出し
        private static bool TrySplitEntryKey_S24(string entryKey, out string raceKey, out int horseNo)
        {
            raceKey = "";
            horseNo = 0;
            if (string.IsNullOrEmpty(entryKey)) return false;

            // 数字だけ抽出
            var chars = entryKey.ToCharArray();
            var sb = new System.Text.StringBuilder(chars.Length);
            for (int i = 0; i < chars.Length; i++)
                if (chars[i] >= '0' && chars[i] <= '9') sb.Append(chars[i]);

            var digits = sb.ToString(); // 期待: YYYYMMDDJJRRHH → 14桁
            if (digits.Length < 14) return false;

            // 上位12桁＝race_key, 末尾2桁＝馬番
            var rk = digits.Substring(0, 12);
            var hnStr = digits.Substring(digits.Length - 2, 2);
            int hn;
            if (!int.TryParse(hnStr, out hn)) return false;

            raceKey = rk;
            horseNo = hn;
            return true;
        }

        // ========== 本体：合成→scores（ボタン） ==========
        private void btnAssembleScores_Click(object sender, EventArgs e)
        {
            try
            {
                MessageBox.Show("btnAssembleScores_Click 起動OK");
                var dtp = this.Controls.Find("dtpYmd", true).FirstOrDefault() as DateTimePicker;
                string ymd = (dtp != null ? dtp.Value : DateTime.Today).ToString("yyyyMMdd");
                string verPro = "pro-" + ymd;

                var sel = GetFactorMixSelection_S24();     // 空なら暫定モード
                bool useGrid = sel.Count > 0;

                // entry_key ごとの集計器（C#7互換：専用クラスを使う）
                var map = new Dictionary<string, ScoreAgg_S24>(StringComparer.Ordinal);

                using (var con = OpenConnectionWithRetry_S24())
                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;

                    // 既存（同ver・当日）を削除
                    cmd.CommandText = "DELETE FROM scores WHERE ver=@v AND substr(entry_key,1,8)=@d;";
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@v", verPro);
                    cmd.Parameters.AddWithValue("@d", ymd);
                    cmd.ExecuteNonQuery();

                    // 当日×factor_values の最新 ts を抽出して読み込み
                    cmd.CommandText = @"
WITH latest AS (
  SELECT entry_key, factor_code, MAX(ts) AS ts
    FROM factor_values
   WHERE substr(entry_key,1,8)=@d
   GROUP BY entry_key, factor_code
)
SELECT f.entry_key, f.factor_code, f.val
  FROM factor_values f
  JOIN latest L
    ON L.entry_key=f.entry_key AND L.factor_code=f.factor_code AND L.ts=f.ts
 WHERE substr(f.entry_key,1,8)=@d
 ORDER BY f.entry_key;";
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@d", ymd);

                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string ek = rd.IsDBNull(0) ? "" : rd.GetString(0);
                            string fc = rd.IsDBNull(1) ? "" : rd.GetString(1);
                            double val = rd.IsDBNull(2) ? 0.0 : rd.GetDouble(2);
                            if (string.IsNullOrEmpty(ek) || string.IsNullOrEmpty(fc)) continue;

                            ScoreAgg_S24 agg;
                            if (!map.TryGetValue(ek, out agg))
                            {
                                agg = new ScoreAgg_S24();
                                map[ek] = agg;
                            }

                            if (useGrid)
                            {
                                for (int i = 0; i < sel.Count; i++)
                                {
                                    var row = sel[i];
                                    if (!fc.Equals(row.FactorCode, StringComparison.OrdinalIgnoreCase)) continue;
                                    if (row.UseRgs) agg.Rgs += val * row.WeightRgs;
                                    if (row.UseAas) agg.Aas += val * row.WeightAas;
                                }
                            }
                            else
                            {
                                // 暫定：全factorを同一重みで加算
                                agg.Rgs += val;
                                agg.Aas += val;
                            }
                        }
                    }

                    // INSERT/REPLACE（race_key / horse_no を必ず付与）
                    cmd.CommandText = @"
INSERT OR REPLACE INTO scores(entry_key, race_key, horse_no, rgs, aas, ver, pop_tag)
VALUES(@ek, @rk, @hn, @r, @a, @v, NULL);";
                    var pEk = cmd.CreateParameter(); pEk.ParameterName = "@ek"; cmd.Parameters.Add(pEk);
                    var pRk = cmd.CreateParameter(); pRk.ParameterName = "@rk"; cmd.Parameters.Add(pRk);
                    var pHn = cmd.CreateParameter(); pHn.ParameterName = "@hn"; cmd.Parameters.Add(pHn);
                    var pR = cmd.CreateParameter(); pR.ParameterName = "@r"; cmd.Parameters.Add(pR);
                    var pA = cmd.CreateParameter(); pA.ParameterName = "@a"; cmd.Parameters.Add(pA);
                    var pV = cmd.CreateParameter(); pV.ParameterName = "@v"; pV.Value = verPro; cmd.Parameters.Add(pV);

                    int ins = 0, skip = 0;
                    foreach (var kv in map)
                    {
                        string ek = kv.Key;
                        ScoreAgg_S24 a = kv.Value;

                        string rk;
                        int hn;
                        if (!TrySplitEntryKey_S24(ek, out rk, out hn))
                        {
                            // entry_key の形式が想定外 → スキップ（NOT NULL 違反を避ける）
                            skip++;
                            continue;
                        }

                        pEk.Value = ek;
                        pRk.Value = rk;
                        pHn.Value = hn;
                        pR.Value = R2_S24(a.Rgs);
                        pA.Value = R2_S24(a.Aas);
                        ins += cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    AppendLog_S24($"pro合成 完了：INSERT/REPLACE={ins} 行, SKIP={skip}（ver={verPro}）");
                }

                // 合成後の画面更新
                RebindGrids_S24();
            }
            catch (Exception ex)
            {
                AppendLog_S24("合成失敗：" + ex);
                MessageBox.Show(ex.Message, "合成エラー");
            }
        }

        // 集計器（C#7互換：タプル代わり）
        private sealed class ScoreAgg_S24
        {
            public double Rgs;
            public double Aas;
        }

        // ========== 使用ver切替（ボタン） ==========
        private void btnUseProVer_Click(object sender, EventArgs e)
        {
            try
            {
                MessageBox.Show("btnUseProVer_Click 起動OK");
                var dtp = this.Controls.Find("dtpYmd", true).FirstOrDefault() as DateTimePicker;
                string ymd = (dtp != null ? dtp.Value : DateTime.Today).ToString("yyyyMMdd");
                string verPro = "pro-" + ymd;

                using (var con = OpenConnectionWithRetry_S24())
                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;

                    // kv を 1件ずつ REPLACE（; で2文まとめず安全に）
                    cmd.CommandText = "INSERT OR REPLACE INTO kv(key,val) VALUES('scores_current_ver', @v);";
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@v", verPro);
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "INSERT OR REPLACE INTO kv(key,val) VALUES('scores_current_ymd', @y);";
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@y", ymd);
                    cmd.ExecuteNonQuery();

                    tx.Commit();
                }

                LoadUsingVerToLabel_S24();   // ラベル更新
                RebindGrids_S24();           // 画面再読込
                AppendLog_S24("使用ver 切替：" + verPro);
            }
            catch (Exception ex)
            {
                AppendLog_S24("使用ver 切替失敗：" + ex);
                MessageBox.Show(ex.Message, "切替エラー");
            }
        }

        // 任意：Form.Load から呼ぶ場合
        private void Form1_Load_Step24Hook_S24(object sender, EventArgs e)
        {
            LoadUsingVerToLabel_S24();
        }



        #endregion // 診断系
        // ===== Step24: ランタイム配線 & グリッド補助 =====

        // クリックハンドラを強制配線（Name が違っていても Text で拾うフォールバック付き）
        private void WireStep24Handlers()
        {
            // 「合成→scores（本実装）」ボタン
            var bAssemble = this.Controls.Find("btnAssembleScores", true).FirstOrDefault() as Button;
            if (bAssemble == null)
                bAssemble = this.Controls.OfType<Button>()
                    .FirstOrDefault(b => (b.Text ?? "").Contains("合成→scores"));

            if (bAssemble != null)
            {
                // あらかじめ外してから付ける（多重実行防止）
                bAssemble.Click -= btnAssembleScores_Click;
                bAssemble.Click += btnAssembleScores_Click;
            }

            // 「使用verをproに切替」ボタン
            var bUsePro = this.Controls.Find("btnUseProVer", true).FirstOrDefault() as Button;
            if (bUsePro == null)
                bUsePro = this.Controls.OfType<Button>()
                    .FirstOrDefault(b => (b.Text ?? "").Contains("使用ver") && (b.Text ?? "").Contains("pro"));

            if (bUsePro != null)
            {
                bUsePro.Click -= btnUseProVer_Click;
                bUsePro.Click += btnUseProVer_Click;
            }

            // FactorMix グリッドのチェックを即時確定させる
            var grid = this.Controls.Find("dgvFactorMix", true).FirstOrDefault() as DataGridView;
            if (grid != null)
            {
                grid.CurrentCellDirtyStateChanged -= DgvFactorMix_CurrentCellDirtyStateChanged;
                grid.CurrentCellDirtyStateChanged += DgvFactorMix_CurrentCellDirtyStateChanged;
                grid.EditMode = DataGridViewEditMode.EditOnEnter; // チェックを入れやすく
            }
        }

        // チェックボックスの変更をその場でコミット
        private void DgvFactorMix_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            var g = sender as DataGridView;
            if (g != null && g.IsCurrentCellDirty)
            {
                g.CommitEdit(DataGridViewDataErrorContexts.Commit);
                g.EndEdit();
                // 反映がわかりやすいようにバインド更新（任意）
                var bs = g.DataSource as BindingSource;
                bs?.ResetBindings(false);
            }
        }

        // フォーム表示時に一度だけ配線＆ラベル更新
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            WireStep24Handlers();         // ←ここが肝。ボタン名が何でも反応するように配線
            Form1_Load_Step24Hook_S24(null, null); // 「使用ver:」ラベル更新
        }

    }

}


