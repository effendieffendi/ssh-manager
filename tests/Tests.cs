using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Tests
{
    const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
    static int passed;

    static object Call(string method, params object[] args)
    {
        return typeof(Manager).GetMethod(method, Flags).Invoke(null, args);
    }

    static T Field<T>(string name)
    {
        return (T)typeof(Manager).GetField(name, Flags).GetValue(null);
    }

    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        Console.WriteLine("OK  " + description);
        passed++;
    }

    static void Reject<T>(Action action, string description) where T : Exception
    {
        try { action(); }
        catch (T) { Check(true, description); return; }
        throw new Exception(description);
    }

    static void TestArguments(Device d)
    {
        string ssh = Manager.Arguments(d, "SSH");
        Check(ssh.Contains("-host=\"192.0.2.10\" -port=22 -user=\"demo\""), "host, port, user");
        Check(ssh.Contains("-openTerm=first -openSFTP=n") && ssh.Contains("-start=login"), "SSH");
        Check(!ssh.Contains("-pw=") && !ssh.Contains("-password="), "no password option");
        Check(Manager.Arguments(d, "SFTP").Contains("-openTerm=never -openSFTP=y"), "SFTP");
        Check(!Manager.Arguments(d, "Edit").Contains("-start=login"), "editor without login");
        Reject<ArgumentException>(() => Manager.Arguments(d, "unknown"), "unknown mode rejected");
        Device invalid = d.Copy();
        invalid.Port = 65536;
        Reject<ArgumentException>(() => Manager.Arguments(invalid, "SSH"), "port range");
        invalid.Port = 22;
        invalid.User = "invalid\"name";
        Reject<ArgumentException>(() => Manager.Arguments(invalid, "SSH"), "quote in username");
        invalid.User = "demo";
        invalid.Host = "host name";
        Reject<ArgumentException>(() => Manager.Arguments(invalid, "SSH"), "invalid host");
        Check(new Device { Host = "2001:db8::1" }.Endpoint == "[2001:db8::1]:22", "IPv6 endpoint");
    }

    static void TestHeader(string root)
    {
        // Minimal artificial header. No real Bitvise file or authentication fields.
        var d = new Device { Profile = Path.Combine(root, "Demo Profile.tlp") };
        Reject<IOException>(() => Manager.Arguments(d, "SSH"), "missing profile");
        byte[] tag = Encoding.ASCII.GetBytes("Tunnelier 9.69");
        byte[] host = Encoding.ASCII.GetBytes("192.0.2.20");
        using (var w = new BinaryWriter(File.Create(d.Profile)))
        {
            w.Write(IPAddress.HostToNetworkOrder(tag.Length));
            w.Write(tag);
            w.Write(IPAddress.HostToNetworkOrder(7));
            w.Write(IPAddress.HostToNetworkOrder(2));
            w.Write(new byte[26]);
            w.Write(IPAddress.HostToNetworkOrder(host.Length));
            w.Write(host);
            w.Write(IPAddress.HostToNetworkOrder(2222));
        }
        Check(Manager.Header(d) && d.Host == "192.0.2.20" && d.Port == 2222, "synthetic 9.x header");
        string args = Manager.Arguments(d, "SSH");
        Check(args.Contains("-profile=\"" + d.Profile + "\"") && !args.Contains("-host=")
            && !args.Contains("-user="), "profile path with spaces, no overrides");
        File.WriteAllBytes(d.Profile, new byte[2]);
        Check(!Manager.Header(d) && d.Host == "" && d.Port == 22, "truncated header resets destination");
    }

    static void TestTcp()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        try { Check(Manager.Tcp("127.0.0.1", port).Result, "loopback open"); }
        finally { listener.Stop(); }
        Check(!Manager.Tcp("127.0.0.1", port).Result, "loopback closed");
    }

    static void TestView(Book book, string root)
    {
        var app = new Application();
        app.Resources = (ResourceDictionary)Call("Resource", "Styles");
        Check(Call("Resource", "Edit") is Window, "editor XAML");
        book.Devices.Add(new Device { Name = "Baza danych", Host = "192.0.2.20", Profile = "demo.tlp", Last = 4 });
        book.Devices.Add(new Device { Name = "Monitoring", Host = "198.51.100.8", Group = "Usługi", User = "demo", Last = 3 });
        book.Devices.Add(new Device { Name = "Serwer WWW", Host = "203.0.113.12", Group = "Usługi", Profile = "www.tlp", Last = 2 });
        Call("Setup", false);
        var window = Field<Window>("window");
        var list = Field<ListBox>("list");
        var search = Field<TextBox>("search");
        var view = (FrameworkElement)window.Content;
        ((Grid)view).Background = window.Background;
        view.Measure(new Size(1030, 596));
        view.Arrange(new Rect(0, 0, 1030, 596));
        view.UpdateLayout();
        Check(list.Items.Count == 5, "initial view");
        var bitmap = new RenderTargetBitmap(1030, 596, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var fs = File.Create(Path.Combine(root, "preview.png"))) encoder.Save(fs);
        search.Text = "192.0.2.10";
        Check(list.Items.Count == 1, "search by IP");
        search.Text = "LABORATORIUM";
        Check(list.Items.Count == 1, "case-insensitive name search");
        search.Text = "www.tlp";
        Check(list.Items.Count == 1, "search by profile");
        search.Text = "unmatched-xyz";
        Check(list.Items.Count == 0, "no results");
        search.Clear();
        var groups = (StackPanel)window.FindName("Groups");
        foreach (Button b in groups.Children)
        {
            if ((string)b.ToolTip != "Usługi") continue;
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            break;
        }
        Check(list.Items.Count == 2, "group filter");
        var filters = (StackPanel)window.FindName("Filters");
        ((Button)filters.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(list.Items.Count == 3 && ((Device)list.Items[0]).Last == 4, "recent order");
        window.Close();
    }

    [STAThread]
    public static int Main()
    {
        try
        {
            var root = AppDomain.CurrentDomain.BaseDirectory;
            if (!new DirectoryInfo(root).Name.StartsWith("test-")) throw new Exception("Use build.ps1 -Test");
            Call("Load");
            Book book = Field<Book>("book");
            Check(book.Devices.Count == 2, "example inventory");
            TestArguments(book.Devices[0]);
            TestHeader(root);
            TestTcp();
            Call("Save");
            Check(File.Exists(Path.Combine(root, "Urzadzenia.xml.bak")), "backup on save");
            Call("Load");
            book = Field<Book>("book");
            Check(book.Devices.Count == 2 && book.Devices[1].Port == 2222, "XML round trip");
            TestView(book, root);
            Console.WriteLine("PASS: " + passed);
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
