using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Crew {
    string[] keyLabels4={"F","P","L","J"};
    string newGameKey4="N";
    const string letters4="BEFGHIJKLMNOPQRSTUW";
    bool spanish4,translating4;
    readonly Dictionary<Control,string> homeLabels4=new Dictionary<Control,string>();
    string hotkeyFile4{get{return Path.Combine(root,"shortcuts4.cfg");}}
    static readonly Dictionary<string,string> es4=new Dictionary<string,string>{
        {"Search","Buscar"},{"Switcher","Ventanas"},{"Dashboard","Panel"},{"Settings","Ajustes"},
        {"History","Historial"},{"Privacy  ▾","Privado  ▾"},{"More  ▾","Más  ▾"},{"Snow on","Nieve sí"},{"Snow off","Nieve no"},
        {"Accounts","Cuentas"},{"+ Add account","+ Añadir cuenta"},{"Arrange","Organizar"},{"All groups  ▾","Todos los grupos  ▾"},
        {"Groups hidden","Grupos ocultos"},{"Sign in","Entrar"},{"Edit profile","Editar"},{"Link","Vincular"},{"Unlink","Desvincular"},
        {"Cancel","Cancelar"},{"Focus","Mostrar"},{"Last game","Último juego"},{"Library","Juegos"},{"Find game","Buscar juego"},
        {"+ Add game","+ Añadir juego"},{"Discover","Explorar"},{"All games","Todos"},{"Pinned","Fijados"},{"Invites","Invitaciones"},
        {"Cover view","Portadas"},{"Library tools  ▾","Opciones  ▾"},{"Pin","Fijar"},{"Unpin","Soltar"},{"Edit","Editar"},
        {"Remove","Quitar"},{"Copy link","Copiar URL"},{"Servers","Servidores"},{"+ Save invite","+ Guardar enlace"},
        {"No account selected","Sin cuenta seleccionada"},{"No matching games","Sin resultados"},{"No pinned games","Sin juegos fijados"},
        {"No saved invites","Sin invitaciones"},{"Add a game to get started","Añade un juego para empezar"},
        {"Checking…","Comprobando…"},{"Manual join","Entrada manual"},{"Ready to launch","Listo para jugar"},
        {"Waiting for Roblox to exit","Esperando el cierre de Roblox"},{"Close other OrbitDock apps","Cierra las otras copias"},
        {"Cannot verify status","Estado desconocido"},{"Add an account","Añade una cuenta"},
        {"Waiting for a window","Esperando una ventana"},{"Choose a game","Elige un juego"},
        {"Focus window","Mostrar ventana"},{"Open game page","Abrir página del juego"},{"Join random server","Unirse a un servidor al azar"},
        {"No private invite","Sin invitación privada"},{"Review private server","Revisar servidor privado"},
        {"Join private server  ▾","Unirse al servidor privado  ▾"},{"Join private server","Unirse al servidor privado"},
        {"Private server invite","Invitación privada"},{"Shared experience","Experiencia compartida"},
        {"Select a Roblox window","Elige una ventana de Roblox"},{"Window linked automatically","Vínculo automático"},
        {"Window linked","Ventana vinculada"},{"Waiting for Roblox","Esperando a Roblox"},{"Not linked","Sin vincular"},
        {"Language and shortcuts…","Idioma y atajos…"},{"Window status unavailable.","Estado de ventana desconocido"},
        {"Use Link to match an open window","Usa Vincular para elegir una ventana"},
        {"Click the matching Roblox window within 15 seconds.","Haz clic en la ventana de Roblox en 15 segundos"},
        {"Waiting for Roblox. Cancel stops auto-link for the selected profile.","Esperando a Roblox. Cancelar detiene la vinculación."},
        {"Add your first account\r\n\r\nChoose a name for this PC, then sign in on Roblox through Edge.","Añade tu primera cuenta\r\n\r\nElige un nombre local y entra en Roblox desde Edge."},
        {"Add a Roblox game link or place ID to get started.","Añade un enlace de Roblox o un ID de lugar"},
        {"No matches. Press Esc to clear the search.","Sin resultados. Pulsa Esc para borrar la búsqueda."},
        {"Pin a game or invite to keep it here.","Fija un juego o una invitación para verlo aquí"},
        {"Select a game and choose Save invite.","Elige un juego y pulsa Guardar enlace"},
        {"Add a game link or a Roblox place ID.","Añade un enlace de juego o un ID de lugar"},
        {"Roblox started first. Finish your games, then exit all Roblox players. Keep OrbitDock open to unlock joining.","Roblox se abrió primero. Termina tus partidas y cierra Roblox. Deja OrbitDock abierto."},
        {"Close other OrbitDock launchers. Keep this one open before starting Roblox.","Cierra las otras copias de OrbitDock. Deja esta abierta antes de iniciar Roblox."},
        {"Checking whether multi-window mode is available.","Comprobando si puedes abrir varias ventanas"},
        {"Add a profile, then sign in through Edge","Añade un perfil y entra en Roblox desde Edge"},
        {"Waiting for the new window. Use Cancel to stop matching if you did not join.","Esperando la ventana nueva. Pulsa Cancelar si no entraste al juego."},
        {"This account already has a linked window. Pick another account or use Unlink if the match is incorrect.","Esta cuenta ya tiene ventana. Elige otra cuenta o pulsa Desvincular para corregirla."},
        {"Wait for the first window to link, or select its profile and click Cancel.","Espera a que se vincule la primera ventana o elige su perfil y pulsa Cancelar."},
        {"Check your username in Edge. Pressing Play may disconnect the current game.","Revisa tu usuario en Edge. Al pulsar Jugar puedes perder la partida actual."},
        {"This invite has no public place ID. Use Join private server, or select a game and save the invite there.","La invitación no tiene ID público. Únete al servidor privado o guarda la invitación en un juego."},
        {"Choose Save invite to add a private server","Pulsa Guardar enlace para añadir un servidor privado"},
        {"Choose matchmaking or a saved private invite","Elige un servidor al azar o una invitación guardada"}
    };
    string translate4(string text){
        if(!spanish4||String.IsNullOrEmpty(text))return text;
        string result;
        if(es4.TryGetValue(text,out result))return result;
        const string accountPrefix="Account  ·  ";
        if(text.StartsWith(accountPrefix,StringComparison.Ordinal))return "Cuenta  ·  "+text.Substring(accountPrefix.Length);
        if(text.EndsWith(" Roblox processes"))return text.Replace(" Roblox processes"," procesos de Roblox");
        if(text=="1 Roblox process")return "1 proceso de Roblox";
        int split=text.IndexOf("   ·   ",StringComparison.Ordinal);
        if(split>0&&es4.TryGetValue(text.Substring(0,split),out result))return result+text.Substring(split);
        if(text.StartsWith("Place "))return "Lugar "+text.Substring(6).Replace("Private invite saved","Invitación guardada");
        return text;
    }
    void localize4(Control c,string original){
        // Preserve user-supplied titles and group names, even if they match a UI phrase.
        homeLabels4[c]=original;
        if((c==detail&&chosen!=null)||(c==groupPicker&&filterGroup!=""&&!streamer))return;
        string updated=translate4(original);
        if(updated==c.Text)return;
        translating4=true;
        try{c.Text=updated;}finally{translating4=false;}
    }
    void updateKeys4(){
        foreach(var pair in homeLabels4.ToArray())localize4(pair.Key,pair.Value);
        Text=spanish4?"OrbitDock 4.0   /   Juegos":"OrbitDock 4.0   /   Game library";
        tips.SetToolTip(query,translate4("Search")+"   Ctrl+"+keyLabels4[0]);
        tips.SetToolTip(pin,translate4("Pin")+"   Ctrl+"+keyLabels4[1]);
        tips.SetToolTip(last,translate4("Last game")+"   Ctrl+"+keyLabels4[2]);
        if(query.IsHandleCreated)SendMessage(query.Handle,0x1501,new IntPtr(1),translate4("Find game"));
        Invalidate(true);
    }
    static bool validKeys4(string keys){
        return keys!=null&&keys.Length==5&&keys.All(c=>letters4.IndexOf(c)>=0)&&keys.Distinct().Count()==5;
    }
    void assignKeys4(string keys){
        if(!validKeys4(keys))return;
        for(int i=0;i<4;i++)keyLabels4[i]=keys[i].ToString();
        newGameKey4=keys[4].ToString();
    }
    void readKeys4(){
        try{
            if(File.Exists(hotkeyFile4)){
                var rows=File.ReadLines(hotkeyFile4).Take(2).ToArray();
                if(rows.Length==2){spanish4=rows[0]=="es";assignKeys4(rows[1]);}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        foreach(Control c in Controls){
            if(!(c is Button||c is Label))continue;
            homeLabels4[c]=c.Text;
            c.TextChanged+=(sender,e)=>{if(!translating4)localize4(c,c.Text);};
        }
        updateKeys4();
    }
    void handleKeys4(object sender,KeyEventArgs e){
        if(e.Modifiers!=Keys.Control||e.KeyValue<65||e.KeyValue>90)return;
        string key=((char)e.KeyValue).ToString();
        if(key==keyLabels4[0]){query.Focus();query.SelectAll();}
        else if(key==keyLabels4[1]){if(pin.Enabled)pin.PerformClick();}
        else if(key==keyLabels4[2]){if(last.Enabled)last.PerformClick();}
        else if(key==keyLabels4[3])showSessions();
        else if(key==newGameKey4)edit(false);
        else return;
        e.SuppressKeyPress=true;
    }
    void keysDialog4(){
        using(var d=dialogBox(spanish4?"Idioma y atajos":"Language and shortcuts",452)){
            note(d,spanish4?"Idioma de inicio":"Home language",20,28,mint);
            var lang=new ComboBox{Bounds=new Rectangle(260,18,216,32),DropDownStyle=ComboBoxStyle.DropDownList};
            lang.Items.AddRange(new[]{"English","Español"});lang.SelectedIndex=spanish4?1:0;d.Controls.Add(lang);
            note(d,spanish4?"Los cuadros de diálogo y la guía siguen en inglés.":"Dialogs and help remain in English.",58,44,muted);
            var combos=new ComboBox[5];
            string[] actions={"Search","Pin","Last game","Switcher","+ Add game"};
            for(int i=0;i<5;i++){
                string title=translate4(actions[i]);
                note(d,title,108+i*44,32,Color.White);
                d.Controls.Add(new Label{Text="Ctrl +",Bounds=new Rectangle(266,108+i*44,72,32),ForeColor=muted});
                var cb=new ComboBox{AccessibleName=title,Bounds=new Rectangle(352,104+i*44,124,32),DropDownStyle=ComboBoxStyle.DropDownList};
                foreach(char letter in letters4)cb.Items.Add(letter.ToString());
                cb.SelectedItem=i==4?newGameKey4:keyLabels4[i];d.Controls.Add(cb);combos[i]=cb;
            }
            var warning=note(d,spanish4?"Usa letras distintas para cada acción.":"Choose a different letter for each action.",330,48,muted);
            actionButton(d,spanish4?"Restablecer":"Reset keys",24,392,140,false,delegate{
                for(int i=0;i<5;i++)combos[i].SelectedItem="FPLJN"[i].ToString();
            });
            d.CancelButton=actionButton(d,translate4("Cancel"),192,392,124,false,()=>d.Close());
            d.AcceptButton=actionButton(d,spanish4?"Guardar":"Save",328,392,148,true,delegate{
                string keys=String.Concat(combos.Select(c=>c.Text));
                if(!validKeys4(keys)){
                    warning.Text=spanish4?"Hay un atajo repetido. Elige otra letra.":"Two actions use the same shortcut. Choose a different letter.";
                    warning.ForeColor=hex("EAB5AD");return;
                }
                bool es=lang.SelectedIndex==1;
                Directory.CreateDirectory(root);safeWrite(hotkeyFile4,new[]{es?"es":"en",keys});
                spanish4=es;assignKeys4(keys);updateKeys4();d.Close();
            });
            fit(d,500,452,scale,false);d.ShowDialog(this);
        }
    }
#if TEST
    void testKeys4(){
        string keys=String.Concat(keyLabels4)+newGameKey4;
        bool before=spanish4;
        try{
            assignKeys4("QPLJN");
            if(keyLabels4[0]!="Q"||validKeys4("QPLJQ")||validKeys4("APLCN"))throw new Exception("Shortcut validation");
            var e=new KeyEventArgs(Keys.Control|Keys.Q);handleKeys4(this,e);
            if(!e.SuppressKeyPress)throw new Exception("Custom shortcut not handled");
            spanish4=true;updateKeys4();
            if(sign.Text!="Entrar"||translate4("Manual join")!="Entrada manual"||translate4("Name 1")!="Name 1")throw new Exception("Home language");
            spanish4=false;updateKeys4();
            if(sign.Text!="Sign in")throw new Exception("English restore");
        }finally{spanish4=before;assignKeys4(keys);updateKeys4();}
        Console.WriteLine("Custom keys, conflicts, Spanish and English passed");
    }
#endif
}
