using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("SSH Manager")]
[assembly: AssemblyVersion("1.0.0.0")]
public class Device : INotifyPropertyChanged
{
    public string Name = "", Group = "Serwery", Host = "", User = "", Profile = "";
    public int Port = 22;
    public bool Approved = false;
    public long Last;
    [XmlIgnore]
    public string Endpoint
    {
        get
        {
            return Host == "" ? "Według profilu" : (Host.Contains(":") ? "[" + Host + "]" : Host) + ":" + Port;
        }
    }

    [XmlIgnore]
    public string Method
    {
        get
        {
            return Profile != "" ? "Profil Bitvise" : User == "" ? "Uzupełnij login" : "Login · " + User;
        }
    }

    [XmlIgnore]
    public string DisplayName
    {
        get
        {
            return Name;
        }
    }

    [XmlIgnore]
    public string GroupName
    {
        get
        {
            return Group;
        }
    }

    [XmlIgnore]
    public string FilePath
    {
        get
        {
            return Profile;
        }
    }

    string status = "Bez testu";
    [XmlIgnore]
    public string Status
    {
        get
        {
            return status;
        }

        set
        {
            status = value;
            if (PropertyChanged != null)
                foreach (string n in new[]
                {
                    "Status",
                    "Dot",
                    "Ink"
                }

                )
                    PropertyChanged(this, new PropertyChangedEventArgs(n));
        }
    }

    [XmlIgnore]
    public string Dot
    {
        get
        {
            return status == "Otwarty" ? "#069C7B" : status == "Brak dostępu" ? "#D56937" : status == "Testuję…" ? "#2D84BD" : "#AFBDCA";
        }
    }

    [XmlIgnore]
    public string Ink
    {
        get
        {
            return status == "Otwarty" ? "#006F59" : status == "Brak dostępu" ? "#9B441B" : "#536B80";
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;
    public Device Copy()
    {
        return new Device
        {
            Name = Name,
            Group = Group,
            Host = Host,
            User = User,
            Profile = Profile,
            Port = Port,
            Approved = Approved,
            Last = Last
        };
    }
}

public class Book
{
    public List<Device> Devices = new List<Device>();
    public List<string> Hidden = new List<string>();
}

public class Manager
{
    static readonly string root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string store = Path.Combine(root, "Urzadzenia.xml");
    static readonly string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    static string client = new[]
    {
        Environment.SpecialFolder.ProgramFilesX86,
        Environment.SpecialFolder.ProgramFiles
    }.Select(f => Path.Combine(Environment.GetFolderPath(f), @"Bitvise SSH Client\BvSsh.exe")).FirstOrDefault(File.Exists);
    static XmlSerializer xml = new XmlSerializer(typeof(Book));
    static Book book;
    static Window window;
    static ListBox list;
    static TextBox search;
    static Forms.NotifyIcon tray;
    static string group = null;
    static bool recent = false;
    static bool probing = false;
    static T Find<T>(string n)
        where T : class
    {
        return window.FindName(n) as T;
    }

    static object Resource(string n)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n + ".xaml"))
            return XamlReader.Load(s);
    }

    static void Info(string text)
    {
        var t = Find<TextBlock>("Info");
        t.Text = text;
        t.ToolTip = text;
    }

    static void Error(Exception e)
    {
        MessageBox.Show(e.GetBaseException().Message, "SSH Manager", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    static bool Ask(string text)
    {
        return MessageBox.Show(window, text, "SSH Manager", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    static bool Same(string a, string b)
    {
        return String.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    static bool IsProfile(string f)
    {
        return Same(Path.GetExtension(f), ".tlp") || Same(Path.GetExtension(f), ".bscp");
    }

    static bool ValidHost(string h)
    {
        return !String.IsNullOrWhiteSpace(h) && h.Length <= 253 && Regex.IsMatch(h, @"^[a-zA-Z0-9._:%-]+$") && Uri.CheckHostName(h) != UriHostNameType.Unknown;
    }

    static bool ValidUser(string u)
    {
        return u.Length <= 128 && !u.Any(Char.IsControl) && !u.Contains("\"") && !u.EndsWith("\\");
    }

    static int ReadInt(BinaryReader r)
    {
        return IPAddress.NetworkToHostOrder(r.ReadInt32());
    }

    // Only the destination in the 9.x profile header is used. Never decode authentication fields.
    public static bool Header(Device d)
    {
        d.Host = "";
        d.Port = 22;
        d.User = "";
        try
        {
            using (var stream = new FileStream(d.Profile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 128))
            using (var r = new BinaryReader(stream))
            {
                int len = ReadInt(r);
                if (len < 12 || len > 32)
                    return false;
                if (!Regex.IsMatch(Encoding.ASCII.GetString(r.ReadBytes(len)), @"^Tunnelier 9\.\d+$"))
                    return false;
                if (ReadInt(r) != 7 || ReadInt(r) != 2)
                    return false;
                stream.Position = 4 + len + 34;
                int count = ReadInt(r);
                if (count < 1 || count > 253)
                    return false;
                string h = Encoding.UTF8.GetString(r.ReadBytes(count));
                int p = ReadInt(r);
                if (!ValidHost(h) || p < 1 || p > 65535)
                    return false;
                d.Host = h;
                d.Port = p;
                return true;
            }
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    static void Save()
    {
        string temp = store + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var s = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            xml.Serialize(s, book);
        if (File.Exists(store))
            File.Replace(temp, store, store + ".bak");
        else
            File.Move(temp, store);
    }

    static void Load()
    {
        if (File.Exists(store))
        {
            using (var s = File.OpenRead(store))
                book = (Book)xml.Deserialize(s);
        }
        else
            book = new Book();
    }

    static Device AddFile(string path)
    {
        path = Path.GetFullPath(path);
        var old = book.Devices.FirstOrDefault(x => Same(x.Profile, path));
        if (old != null)
            return old;
        var d = new Device
        {
            Name = Path.GetFileNameWithoutExtension(path),
            Profile = path,
            Group = "Profile Bitvise"
        };
        Header(d);
        book.Devices.Add(d);
        book.Hidden.RemoveAll(f => Same(f, path));
        return d;
    }

    static void Scan()
    {
        foreach (var d in book.Devices.Where(x => x.Profile != ""))
        {
            var host = d.Host;
            var port = d.Port;
            Header(d);
            if (host != d.Host || port != d.Port)
            {
                d.Status = "Bez testu";
                d.Approved = false;
            }
        }

        var dirs = new[]
        {
            docs,
            Path.Combine(docs, "SSH"),
            Path.Combine(root, "Profile"),
            @"C:\SSH"
        };
        foreach (var dir in dirs.Where(Directory.Exists))
        {
            try
            {
                foreach (var f in Directory.GetFiles(dir).Where(IsProfile))
                {
                    if (book.Hidden.Any(p => Same(p, f)))
                        continue;
                    var check = new Device
                    {
                        Profile = f
                    };
                    if (Header(check))
                        AddFile(f);
                }
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }
        }
    }

    public static string Arguments(Device d, string mode)
    {
        string a = "-profileLoad=blank";
        if (d.Profile != "")
        {
            if (!IsProfile(d.Profile) || d.Profile.Contains("\"") || !File.Exists(d.Profile))
                throw new IOException("Nie znaleziono pliku profilu. Wybierz właściwy plik w edycji urządzenia.");
            a += " -profile=\"" + d.Profile + "\"";
        }
        else
        {
            if (!ValidHost(d.Host) || !ValidUser(d.User) || d.Port < 1 || d.Port > 65535)
                throw new ArgumentException("Sprawdź host, port i login.");
            a += " -host=\"" + d.Host + "\" -port=" + d.Port;
            if (d.User != "")
                a += " -user=\"" + d.User + "\"";
        }

        if (mode == "Edit")
            return a;
        if (mode != "SSH" && mode != "SFTP")
            throw new ArgumentException("Nieznany tryb.");
        a += mode == "SSH" ? " -openTerm=first -openSFTP=n" : " -openTerm=never -openSFTP=y";
        return a + " -openRDP=never -start=login";
    }

    static void Launch(Device d, string mode)
    {
        if (d == null)
            return;
        try
        {
            if (client == null)
                throw new FileNotFoundException("Nie znaleziono Bitvise SSH Client w Program Files.");
            if (d.Profile != "" && File.Exists(d.Profile))
            {
                string h = d.Host;
                int p = d.Port;
                bool ok = Header(d);
                if (d.Host != h || d.Port != p)
                {
                    d.Approved = false;
                    d.Status = "Bez testu";
                    Refresh(d);
                }

                if (!d.Approved || !ok)
                {
                    if (!Ask("Otworzyć profil w Bitvise?\n\n" + d.Profile + "\n" + d.Endpoint + "\n\nKorzystaj tylko z własnych lub zaufanych profili. Profil może uruchamiać polecenia po zalogowaniu."))
                        return;
                    d.Approved = ok;
                }
            }
            else if (d.Profile == "" && d.User == "" && mode != "Edit")
            {
                if (!Edit(d, false) || (d.User == "" && d.Profile == ""))
                    return;
                if (d.Profile != "")
                {
                    Launch(d, mode);
                    return;
                }
            }

            var args = Arguments(d, mode);
            Process.Start(new ProcessStartInfo(client, args) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(client) });
            if (mode != "Edit")
                d.Last = DateTime.UtcNow.Ticks;
            Save();
            Refresh(d);
            Info(mode == "Edit" ? "W Bitvise użyj „Save profile as”, a następnie przypisz plik w edycji urządzenia." : "Uruchomiono Bitvise  ·  " + d.Name + "  /  " + mode);
        }
        catch (Exception e)
        {
            Error(e);
        }
    }

    static OpenFileDialog Picker(bool multi)
    {
        return new OpenFileDialog
        {
            Title = "Wybierz zaufany profil Bitvise",
            Filter = "Profile Bitvise (*.tlp, *.bscp)|*.tlp;*.bscp",
            Multiselect = multi,
            InitialDirectory = docs,
            CheckFileExists = true
        };
    }

    static bool Edit(Device target, bool add)
    {
        Device d = target.Copy();
        Window w = (Window)Resource("Edit");
        w.Owner = window;
        w.Title = add ? "Dodaj urządzenie" : "Edytuj urządzenie";
        ((TextBlock)w.FindName("Header")).Text = w.Title;
        Func<string, TextBox> tb = n => (TextBox)w.FindName(n);
        var groups = (ComboBox)w.FindName("Group");
        groups.ItemsSource = book.Devices.Select(x => x.Group).Distinct().OrderBy(x => x).ToList();
        groups.Text = d.Group;
        tb("EntryName").Text = d.Name;
        Action fields = () =>
        {
            bool prof = d.Profile != "";
            tb("File").Text = prof ? Path.GetFileName(d.Profile) : "";
            tb("File").ToolTip = d.Profile;
            tb("Host").Text = d.Host;
            tb("Port").Text = prof && d.Host == "" ? "" : d.Port.ToString();
            tb("User").Text = prof ? "Z profilu Bitvise" : d.User;
            foreach (string n in new[]
            {
                "Host",
                "Port",
                "User"
            }

            )
                tb(n).IsEnabled = !prof;
            ((Button)w.FindName("Unlink")).IsEnabled = prof;
            ((TextBlock)w.FindName("Description")).Text = prof ? "Host, port i login zmienisz w Bitvise. Przyciskiem × możesz odłączyć profil bez usuwania pliku." : "Hasło lub klucz ustawisz w Bitvise. Aby zapamiętać logowanie, zapisz tam profil i przypisz go tutaj.";
        };
        fields();
        ((Button)w.FindName("Browse")).Click += delegate
        {
            var dlg = Picker(false);
            if (dlg.ShowDialog(w) != true)
                return;
            d.Profile = dlg.FileName;
            Header(d);
            d.Approved = false;
            fields();
            if (tb("EntryName").Text.Trim() == "")
                tb("EntryName").Text = Path.GetFileNameWithoutExtension(d.Profile);
        };
        ((Button)w.FindName("Unlink")).Click += delegate
        {
            d.Profile = "";
            d.Approved = false;
            fields();
        };
        ((Button)w.FindName("Save")).Click += delegate
        {
            try
            {
                d.Name = tb("EntryName").Text.Trim();
                d.Group = groups.Text.Trim();
                if (d.Group == "")
                    d.Group = "Inne";
                if (d.Name == "")
                    throw new ArgumentException("Podaj nazwę urządzenia.");
                if (d.Profile == "")
                {
                    d.Host = tb("Host").Text.Trim();
                    d.User = tb("User").Text.Trim();
                    if (!ValidHost(d.Host))
                        throw new ArgumentException("Podaj adres IP lub nazwę hosta bez numeru portu.");
                    if (!Int32.TryParse(tb("Port").Text, out d.Port) || d.Port < 1 || d.Port > 65535)
                        throw new ArgumentException("Port musi być liczbą od 1 do 65535.");
                    if (!ValidUser(d.User) || d.User == "")
                        throw new ArgumentException("Podaj login SSH.");
                }
                else if (!File.Exists(d.Profile))
                    throw new IOException("Wybierz istniejący profil.");
                w.DialogResult = true;
            }
            catch (Exception e)
            {
                MessageBox.Show(w, e.Message, "Sprawdź dane");
            }
        };
        w.ContentRendered += delegate
        {
            tb(!add && d.User == "" && d.Profile == "" ? "User" : "EntryName").Focus();
        };
        if (w.ShowDialog() != true)
            return false;
        if (d.Profile != "")
        {
            var other = book.Devices.FirstOrDefault(x => x != target && Same(x.Profile, d.Profile));
            if (other != null)
            {
                if (!Ask("Profil ma już wpis „" + other.Name + "”. Połączyć oba wpisy pod nazwą „" + d.Name + "”? Plik pozostanie bez zmian."))
                    return false;
                book.Devices.Remove(other);
                d.Last = Math.Max(other.Last, d.Last);
            }

            book.Hidden.RemoveAll(f => Same(f, d.Profile));
        }

        if (target.Profile != "" && !Same(target.Profile, d.Profile))
            book.Hidden.Add(target.Profile);
        target.Name = d.Name;
        target.Group = d.Group;
        target.Profile = d.Profile;
        target.Approved = d.Approved;
        target.Host = d.Host;
        target.Port = d.Port;
        target.User = d.User;
        target.Last = d.Last;
        target.Status = "Bez testu";
        if (add)
            book.Devices.Add(target);
        Save();
        Reset(target);
        Info("Zapisano urządzenie  ·  " + target.Name);
        return true;
    }

    static void Menu(Button b, Device d)
    {
        var m = new ContextMenu
        {
            PlacementTarget = b,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
        };
        Action<string, Action> item = (label, f) =>
        {
            var mi = new MenuItem
            {
                Header = label
            };
            mi.Click += delegate
            {
                f();
            };
            m.Items.Add(mi);
        };
        item("Edytuj urządzenie", () => Edit(d, false));
        item(d.Profile == "" ? "Skonfiguruj w Bitvise…" : "Edytuj profil w Bitvise…", () => Launch(d, "Edit"));
        if (d.Host != "")
            item("Kopiuj adres", () => Clipboard.SetText(d.Host));
        m.Items.Add(new Separator());
        item("Usuń z listy", () =>
        {
            if (!Ask("Usunąć „" + d.Name + "” z listy? Pliki Bitvise pozostaną na dysku."))
                return;
            if (d.Profile != "")
                book.Hidden.Add(d.Profile);
            book.Devices.Remove(d);
            Save();
            Reset(null);
            Info("Usunięto wpis z listy.");
        });
        m.IsOpen = true;
    }

    static void Nav(string panel, string label, string key, bool history, string symbol, int total)
    {
        bool active = group == key && recent == history;
        var line = new DockPanel();
        var count = new TextBlock
        {
            Text = total.ToString(),
            Foreground = Brushes.LightSteelBlue,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(count, Dock.Right);
        line.Children.Add(count);
        line.Children.Add(new TextBlock { Text = symbol, FontFamily = new FontFamily("Segoe MDL2 Assets"), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, Foreground = active ? Brushes.Aquamarine : Brushes.LightSteelBlue });
        line.Children.Add(new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 4, 0) });
        var b = new Button
        {
            Content = line,
            ToolTip = label,
            Padding = new Thickness(11, 10, 11, 10),
            Margin = new Thickness(0, 1, 0, 1),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Foreground = Brushes.White,
            Background = active ? new SolidColorBrush(Color.FromRgb(37, 71, 91)) : Brushes.Transparent,
            BorderBrush = Brushes.Transparent
        };
        b.Click += delegate
        {
            group = key;
            recent = history;
            search.Clear();
            Refresh(null);
        };
        Find<StackPanel>(panel).Children.Add(b);
    }

    static void Refresh(Device pick)
    {
        Find<StackPanel>("Filters").Children.Clear();
        Find<StackPanel>("Groups").Children.Clear();
        Nav("Filters", "Wszystkie", null, false, "\uE8B7", book.Devices.Count);
        Nav("Filters", "Ostatnie", null, true, "\uE81C", book.Devices.Count(d => d.Last > 0));
        foreach (var g in book.Devices.GroupBy(d => d.Group).OrderBy(g => g.Key))
            Nav("Groups", g.Key, g.Key, false, "\uE8B7", g.Count());
        Find<TextBlock>("TitleText").Text = recent ? "Ostatnio używane" : group ?? "Urządzenia";
        Filter(pick);
        if (tray != null)
        {
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Pokaż SSH Manager", null, delegate
            {
                Restore();
            });
            menu.Items.Add(new Forms.ToolStripSeparator());
            foreach (var d in book.Devices.OrderByDescending(x => x.Last).ThenBy(x => x.Name).Take(12))
            {
                var entry = new Forms.ToolStripMenuItem(d.Name.Replace("&", "&&"));
                entry.DropDownItems.Add("Terminal SSH", null, delegate
                {
                    Restore();
                    Launch(d, "SSH");
                });
                entry.DropDownItems.Add("SFTP", null, delegate
                {
                    Restore();
                    Launch(d, "SFTP");
                });
                menu.Items.Add(entry);
            }

            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Zakończ", null, delegate
            {
                window.Close();
            });
            var old = tray.ContextMenuStrip;
            tray.ContextMenuStrip = menu;
            if (old != null)
                old.Dispose();
        }
    }

    static void Filter(Device pick)
    {
        var q = search.Text.Trim();
        Find<TextBlock>("Hint").Visibility = search.Text == "" ? Visibility.Visible : Visibility.Hidden;
        Find<Button>("Clear").Visibility = search.Text == "" ? Visibility.Hidden : Visibility.Visible;
        var matches = book.Devices.Where(d => (group == null || d.Group == group) && (!recent || d.Last > 0) && (d.Name + " " + d.Group + " " + d.Host + " " + d.User + " " + Path.GetFileName(d.Profile)).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0);
        var rows = (recent ? matches.OrderByDescending(d => d.Last) : matches.OrderBy(d => d.Name)).ToList();
        list.ItemsSource = rows;
        list.SelectedItem = rows.Contains(pick) ? pick : rows.FirstOrDefault();
        if (list.SelectedItem != null)
            list.ScrollIntoView(list.SelectedItem);
        var empty = Find<TextBlock>("Empty");
        empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        empty.Text = q != "" ? "Brak pasujących urządzeń" : recent ? "Tu pojawią się ostatnio używane urządzenia." : "Dodaj urządzenie lub wczytaj profil Bitvise.";
        Find<TextBlock>("Count").Text = "Wyświetlono " + rows.Count + " z " + book.Devices.Count;
        Find<Button>("Probe").IsEnabled = !probing && rows.Any(d => d.Host != "");
    }

    static void Reset(Device pick)
    {
        group = null;
        recent = false;
        search.Clear();
        Refresh(pick);
    }

    public static async Task<bool> Tcp(string h, int p)
    {
        try
        {
            IPAddress address;
            var family = IPAddress.TryParse(h, out address) ? address.AddressFamily : AddressFamily.InterNetworkV6;
            using (var c = new TcpClient(family))
            {
                if (address == null)
                    c.Client.DualMode = true;
                var connect = c.ConnectAsync(h, p);
                if (await Task.WhenAny(connect, Task.Delay(2200)) != connect)
                {
                    Observe(connect);
                    return false;
                }

                await connect;
                return c.Connected;
            }
        }
        catch (Exception)
        {
            return false;
        }
    }

    static async void Observe(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception)
        {
        }
    }

    static async void Probe()
    {
        if (probing)
            return;
        var rows = list.Items.Cast<Device>().Where(d => ValidHost(d.Host) && d.Port > 0 && d.Port <= 65535).ToArray();
        if (rows.Length == 0)
            return;
        probing = true;
        Find<Button>("Probe").IsEnabled = false;
        Info("Sprawdzam dostępność portów TCP bez logowania…");
        try
        {
            using (var gate = new SemaphoreSlim(6))
            {
                await Task.WhenAll(rows.Select(async d =>
                {
                    string h = d.Host;
                    int p = d.Port;
                    d.Status = "Testuję…";
                    await gate.WaitAsync();
                    try
                    {
                        bool ok = await Tcp(h, p);
                        if (h == d.Host && p == d.Port)
                            d.Status = ok ? "Otwarty" : "Brak dostępu";
                    }
                    finally
                    {
                        gate.Release();
                    }
                }));
            }

            Info("Test TCP  ·  " + DateTime.Now.ToString("HH:mm:ss") + "    Otwarte porty — " + rows.Count(d => d.Status == "Otwarty") + " z " + rows.Length + ".  Test nie potwierdza logowania SSH.");
        }
        finally
        {
            probing = false;
            Find<Button>("Probe").IsEnabled = list.Items.Cast<Device>().Any(d => d.Host != "");
        }
    }

    static void Restore()
    {
        window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
    }

    static void Setup(bool interactive)
    {
        window = (Window)Resource("Main");
        list = Find<ListBox>("List");
        search = Find<TextBox>("Search");
        if (interactive)
        {
            tray = new Forms.NotifyIcon
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),
                Text = "SSH Manager",
                Visible = true
            };
            tray.DoubleClick += delegate
            {
                Restore();
            };
            window.Closed += delegate
            {
                tray.Visible = false;
                tray.Dispose();
            };
        }

        Find<TextBlock>("Client").Text = client == null ? "Nie znaleziono Bitvise" : "Bitvise SSH Client  " + FileVersionInfo.GetVersionInfo(client).ProductVersion;
        search.TextChanged += delegate
        {
            Filter(null);
        };
        Find<Button>("Clear").Click += delegate
        {
            search.Clear();
            search.Focus();
        };
        Find<Button>("Tray").Click += delegate
        {
            window.Hide();
        };
        Find<Button>("Help").Click += delegate
        {
            MessageBox.Show(window, "1. Przy urządzeniu wybierz ⋯ i otwórz konfigurację w Bitvise.\n\n2. W zakładce Login ustaw klucz publiczny lub wybierz password i zaznacz Store encrypted password in profile. Przy zapisie ogranicz dostęp do bieżącego użytkownika Windows.\n\n3. Użyj Save profile as i zapisz plik w Dokumentach. W managerze wybierz ⋯ → Edytuj urządzenie → Wybierz… i przypisz profil.\n\nManager wczytuje profile z Dokumentów, Dokumenty\\SSH, C:\\SSH i katalogu Profile obok aplikacji. Inne pliki dodaj przez Wczytaj profil. Używaj zaufanych profili i sprawdzaj odcisk klucza serwera.\n\nCtrl+F — szukaj     F5 — sprawdź porty     Enter — SSH", "Logowanie w Bitvise");
        };
        Find<Button>("Add").Click += delegate
        {
            Edit(new Device { Group = group ?? "Serwery" }, true);
        };
        Find<Button>("Import").Click += delegate
        {
            var dialog = Picker(true);
            if (dialog.ShowDialog(window) != true)
                return;
            Device last = null;
            foreach (string f in dialog.FileNames)
                if (IsProfile(f))
                    last = AddFile(f);
            Save();
            Reset(last);
            Info("Wczytano profile Bitvise. Pliki pozostały w oryginalnym miejscu.");
        };
        Find<Button>("Reload").Click += delegate
        {
            Scan();
            Save();
            Reset(null);
            Info("Odświeżono listę profili Bitvise.");
        };
        Find<Button>("Probe").Click += delegate
        {
            Probe();
        };
        list.AddHandler(Button.ClickEvent, new RoutedEventHandler((sender, e) =>
        {
            var b = e.OriginalSource as Button;
            if (b == null)
                return;
            var d = b.DataContext as Device;
            if (d == null)
                return;
            list.SelectedItem = d;
            if ((string)b.Tag == "Menu")
                Menu(b, d);
            else
                Launch(d, (string)b.Tag);
        }));
        list.PreviewMouseLeftButtonDown += (sender, e) =>
        {
            if (e.ClickCount != 2)
                return;
            DependencyObject x = e.OriginalSource as DependencyObject;
            while (x != null && x != list)
            {
                if (x is Button)
                    return;
                if (x is ListBoxItem)
                {
                    e.Handled = true;
                    Launch(((ListBoxItem)x).Content as Device, "SSH");
                    return;
                }

                x = VisualTreeHelper.GetParent(x);
            }
        };
        window.PreviewKeyDown += (sender, e) =>
        {
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.F5)
            {
                Probe();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                search.Clear();
            }
            else if (e.Key == Key.Down && search.IsKeyboardFocusWithin && list.SelectedItem != null)
            {
                list.Focus();
                ((ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem)).Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && (search.IsKeyboardFocusWithin || list.IsKeyboardFocusWithin) && !(Keyboard.FocusedElement is Button))
            {
                e.Handled = true;
                Launch(list.SelectedItem as Device, "SSH");
            }
        };
        Refresh(null);
        Info("Hasła i klucze obsługuje Bitvise.  Wybierz ⋯, aby skonfigurować logowanie.");
    }

    [STAThread]
    public static int Main(string[] args)
    {
        bool test = args.Contains("--check");
        try
        {
            var app = new Application();
            app.Resources = (ResourceDictionary)Resource("Styles");
            Load();
            Scan();
            if (test)
            {
                Setup(false);
                window.Show();
                window.UpdateLayout();
                var edit = (Window)Resource("Edit");
                edit.Owner = window;
                edit.Show();
                edit.UpdateLayout();
                edit.Close();
                foreach (var d in book.Devices)
                {
                    Console.WriteLine(d.Name + " | " + d.Endpoint + " | " + d.Method);
                    foreach (string mode in new[]
                    {
                        "SSH",
                        "SFTP",
                        "Edit"
                    }

                    )
                    {
                        var a = Arguments(d, mode);
                        if (a.Contains("-pw=") || a.Contains("-hide=") || (mode == "Edit") == a.Contains("-start=login") || (d.Profile != "" && a.Contains("-host=")))
                            throw new Exception("arguments");
                    }
                }

                search.Text = "unmatched_xyz_test_";
                if (list.Items.Count != 0)
                    throw new Exception("filter");
                search.Clear();
                if (list.Items.Count != book.Devices.Count)
                    throw new Exception("rows");
                Console.WriteLine("OK " + book.Devices.Count);
                window.Close();
                return 0;
            }

            using (var mt = new Mutex(false, @"Local\SSHManager_Bitvise_19D774A7"))
            {
                bool owner;
                try
                {
                    owner = mt.WaitOne(0);
                }
                catch (AbandonedMutexException)
                {
                    owner = true;
                }

                if (!owner)
                {
                    MessageBox.Show("SSH Manager jest już uruchomiony. Otwórz okno dwuklikiem na ikonie obok zegara.");
                    return 0;
                }

                app.DispatcherUnhandledException += (s, e) =>
                {
                    Error(e.Exception);
                    e.Handled = true;
                };
                Save();
                Setup(true);
                app.Run(window);
                mt.ReleaseMutex();
            }

            return 0;
        }
        catch (Exception e)
        {
            if (test)
                Console.Error.WriteLine(e);
            else
                Error(e);
            return 1;
        }
    }
}
