using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

partial class Crew {
    string releaseRepo4="", releasePin4="";
    bool releaseEnabled4;
    string releasePrefs4 {get{return Path.Combine(root,"release-settings.tsv");}}
    class PublicRelease4 {
        public string tag_name {get;set;}
        public bool? draft {get;set;}
        public bool? prerelease {get;set;}
        public string html_url {get;set;}
    }
    static bool validRepo4(string repo){
        return Regex.IsMatch(repo??"",@"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_.-]{1,100}\z") &&
            !repo.EndsWith("/.")&&!repo.EndsWith("/..");
    }
    static string fingerprint4(string input){
        string fp=(input??"").Replace(" ","").Replace(":","").Replace("-","").ToUpperInvariant();
        if(!Regex.IsMatch(fp,@"\A[0-9A-F]{64}\z"))throw new FormatException("Use 64 hexadecimal digits for a SHA-256 certificate fingerprint.");
        return fp;
    }
    static Version releaseVersion4(string repo,PublicRelease4 info,out string page){
        if(!validRepo4(repo)||info==null||info.draft!=false||info.prerelease!=false||
            !Regex.IsMatch(info.tag_name??"",@"\A[vV]?[0-9]{1,5}(?:\.[0-9]{1,5}){1,3}\z"))
            throw new FormatException("Expected a published stable release with a version tag such as v4.1.0.");
        page="https://github.com/"+repo+"/releases/tag/"+info.tag_name;
        if(!String.Equals(info.html_url,page,StringComparison.OrdinalIgnoreCase))
            throw new FormatException("The release page did not match the selected repository.");
        var v=new Version(info.tag_name.TrimStart('v','V'));
        return new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision));
    }
    static PublicRelease4 fetchRelease4(string repo){
        if(!validRepo4(repo))throw new FormatException("Enter a public repository in owner/repo format.");
        if(ServicePointManager.SecurityProtocol!=0)ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        // Share the bounded HTTPS reader with artwork. It sends no cookies or credentials and rejects redirects.
        byte[] bytes=artBytes(new Uri("https://api.github.com/repos/"+repo+"/releases/latest"),1024*1024);
        if(bytes==null)throw new IOException("No readable public release was found.");
        return new JavaScriptSerializer().Deserialize<PublicRelease4>(Encoding.UTF8.GetString(bytes));
    }
    void startReleaseCheck(){
        try{
            if(!File.Exists(releasePrefs4))return;
            var rows=File.ReadAllLines(releasePrefs4);
            if(rows.Length!=3)return;
            releaseRepo4=validRepo4(rows[0])?rows[0]:"";
            releasePin4=rows[1];
            releaseEnabled4=rows[2]=="1"&&releaseRepo4!="";
            if(releaseEnabled4&&!testing)checkRelease4(this,releaseRepo4,null);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    async void checkRelease4(Form owner,string repo,Button manual){
        if(testing)return;
        if(manual!=null){manual.Enabled=false;manual.Text="Checking…";}
        try{
            var info=await Task.Run(()=>fetchRelease4(repo));
            if(owner.IsDisposed||owner.Disposing)return;
            if(manual==null&&(!releaseEnabled4||releaseRepo4!=repo||!Visible||!Enabled||WindowState==FormWindowState.Minimized))return;
            string page;
            var available=releaseVersion4(repo,info,out page);
            if(available<=typeof(Crew).Assembly.GetName().Version){
                if(manual!=null)MessageBox.Show(owner,"No newer stable version found in "+repo+".","GitHub releases");
                return;
            }
            string message=repo+" published "+info.tag_name+". Open the GitHub release page in your browser?\r\n\r\nVerify the publisher before running an update. Nothing is installed automatically.";
            if(MessageBox.Show(owner,message,"GitHub releases",MessageBoxButtons.YesNo,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                Process.Start(new ProcessStartInfo(page){UseShellExecute=true});
        }catch(Exception ex){
            if(manual!=null&&!owner.IsDisposed)MessageBox.Show(owner,"Could not check this repository. Confirm it has a public stable release.\r\n\r\n"+ex.Message,"GitHub releases");
        }finally{
            if(manual!=null&&!manual.IsDisposed){manual.Text="Check now";manual.Enabled=true;}
        }
    }
    static string signerResult4(string status,string fingerprint,string expected){
        if(status!="Valid")return "Windows could not verify this signature. Status: "+status+". No publisher was verified.";
        string fp=fingerprint4(fingerprint);
        if(expected!=""&&fingerprint4(expected)!=fp)return "The signer does not match your saved fingerprint. Do not run this file.\r\n\r\nSigner SHA-256\r\n"+fp;
        return (expected==""?"Windows reports a valid signature. No publisher fingerprint was supplied.":"Windows reports a valid signature and the signer matches your fingerprint.")+"\r\n\r\nSigner SHA-256\r\n"+fp;
    }
    static string verifyLocal4(string path,string expected){
        if(Path.GetExtension(path).ToLowerInvariant()!=".exe"||!File.Exists(path)||new Uri(path).IsUnc)
            throw new IOException("Choose a local executable.");
        // Fixed command and literal path via environment. Never execute the selected file or interpret its name as code.
        const string script="$ErrorActionPreference='Stop'; $s=Get-AuthenticodeSignature -LiteralPath $env:ORBITDOCK_VERIFY_FILE; [Console]::WriteLine($s.Status.ToString()); if($s.Status.ToString() -eq 'Valid'){ $sha=[Security.Cryptography.SHA256]::Create(); [Console]::WriteLine([BitConverter]::ToString($sha.ComputeHash($s.SignerCertificate.RawData))) }";
        string sys=Environment.SystemDirectory;
        var psi=new ProcessStartInfo(Path.Combine(sys,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoLogo -NoProfile -NonInteractive -Command \""+script+"\""){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=sys,RedirectStandardOutput=true,WindowStyle=ProcessWindowStyle.Hidden
        };
        psi.EnvironmentVariables["ORBITDOCK_VERIFY_FILE"]=path;
        psi.EnvironmentVariables["PSModulePath"]=Path.Combine(sys,@"WindowsPowerShell\v1.0\Modules");
        using(var p=Process.Start(psi)){
            if(!p.WaitForExit(30000)){
                try{p.Kill();}catch(InvalidOperationException){}
                throw new IOException("Signature verification timed out.");
            }
            if(p.ExitCode!=0)throw new IOException("Windows PowerShell could not verify this signature.");
            return signerResult4(p.StandardOutput.ReadLine()??"Unknown",p.StandardOutput.ReadLine(),expected);
        }
    }
    async void verifyButton4(Form owner,Button b,string path,string pinValue){
        b.Enabled=false;b.Text="Verifying…";
        try{
            string result=await Task.Run(()=>verifyLocal4(path,pinValue));
            if(!owner.IsDisposed)MessageBox.Show(owner,Path.GetFileName(path)+"\r\n\r\n"+result,"Windows signature");
        }catch(Exception ex){if(!owner.IsDisposed)MessageBox.Show(owner,ex.Message,"Windows signature");}
        finally{if(!b.IsDisposed){b.Text="Verify EXE…";b.Enabled=true;}}
    }
    void releaseSettings(){
        using(var d=dialogBox("OrbitDock   /   GitHub releases",468)){
            note(d,"Public GitHub repository",16,24,mint);
            var repo=textField(d,releaseRepo4,44,140);repo.AccessibleName="GitHub owner and repository";
            note(d,"Enter owner/repo from a trusted publisher. Checks contact GitHub and offer to open a release page in your browser.",84,52,muted);
            var auto=new CheckBox{Checked=releaseEnabled4,Text="Check on startup",Bounds=new Rectangle(24,144,244,36),ForeColor=textInk};
            d.Controls.Add(auto);
            Button now=null;
            now=actionButton(d,"Check now",308,144,168,false,delegate{checkRelease4(d,repo.Text.Trim(),now);});
            note(d,"Expected signer certificate SHA-256   /   Optional",208,24,mint);
            var pinBox=textField(d,releasePin4,236,128);pinBox.AccessibleName="Expected signing certificate fingerprint";
            note(d,"Get this fingerprint from the publisher separately. Windows PowerShell checks a local EXE without running it. The fingerprint identifies a certificate, not the file checksum.",280,76,muted);
            Button verify=null;
            verify=actionButton(d,"Verify EXE…",24,404,146,false,delegate{
                string pinValue=pinBox.Text.Trim()==""?"":fingerprint4(pinBox.Text);
                using(var pick=new OpenFileDialog{Title="Verify a local EXE",Filter="Executable|*.exe"}){
                    if(pick.ShowDialog(d)==DialogResult.OK)verifyButton4(d,verify,pick.FileName,pinValue);
                }
            });
            d.CancelButton=actionButton(d,"Cancel",196,404,108,false,d.Close);
            d.AcceptButton=actionButton(d,"Save",316,404,160,true,delegate{
                string name=repo.Text.Trim(),pinValue=pinBox.Text.Trim()==""?"":fingerprint4(pinBox.Text);
                if((auto.Checked||name!="")&&!validRepo4(name))throw new FormatException("Use owner/repo format, without a URL.");
                Directory.CreateDirectory(root);safeWrite(releasePrefs4,new[]{name,pinValue,auto.Checked?"1":"0"});
                releaseRepo4=name;releasePin4=pinValue;releaseEnabled4=auto.Checked;d.Close();
            });
            fit(d,500,468,scale,false);d.ShowDialog(this);
        }
    }
#if TEST
    void testReleases4(){
        if(validRepo4("foo/..")||validRepo4("one/two/three")||validRepo4("a/b?q=1")||validRepo4("foo.bar/test"))throw new Exception("Unexpected repository");
        string page;
        var item=new PublicRelease4{draft=false,prerelease=false,tag_name="v4.1",html_url="https://github.com/owner/project/releases/tag/v4.1"};
        if(releaseVersion4("owner/project",item,out page)!=new Version(4,1,0,0))throw new Exception("GitHub release parsing");
        item.prerelease=true;
        try{releaseVersion4("owner/project",item,out page);throw new Exception("Accepted preview");}catch(FormatException){}
        item.prerelease=false;item.html_url="https://example.org";
        try{releaseVersion4("owner/project",item,out page);throw new Exception("Unexpected release page");}catch(FormatException){}
        var a=new string('A',64);var b=new string('b',64);
        if(!signerResult4("NotSigned",null,a).Contains("could not")||!signerResult4("Valid",a,b).Contains("does not match")||!signerResult4("Valid",a,a).Contains("matches"))throw new Exception("Signer comparisons");
        Console.WriteLine("Release metadata, stable version, page and signer checks passed offline");
    }
#endif
}
