
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Jypeli;
    using Jypeli.Assets;
    using Jypeli.Controls;
    using Jypeli.Effects;
    using Jypeli.Widgets;

    namespace Keraakyla; 
    /// @author aaelriih
    /// <summary>
    /// Kylän keräyspeli, kerää mökit koriin, kunnes pääset pormestariksi asti!
    /// Idea on se että taivaalta tippuu taloja ja kiviä ja taloja keräämällä saa kylän, kivistä miinusta ja 3 iskusta kiveen game over
    /// </summary>

    public class keraakyla : PhysicsGame
    {
        
        private const double KorinLeveys = 80.0;
        private const double KorinKorkeus = 35.0;
        private const double KorinNopeus = 400.0;
        private const double KorinReunaMarginaali = 50.0;
        private const double EsineenKoko = 40.0;
        private const double PutoamisNopeus = -220.0;
        private const double PudotusVali = 1.1;
        private const double TalonTodennakoisyys = 0.65;
        private const int TalostaPisteita = 1;
        private const int KivestaMiinusta = 1;
        private const int MaxKiviOsumat = 3;
        private const int KylanbossRaja = 10;
        private const int PormestariRaja = 21;
        
        /// <summary>  kori alareunassa johon kerätään.</summary>
        private PhysicsObject kori; 
        
        /// <summary>Pelaajan pistelaskuri.</summary>
        private IntMeter _pisteet;

        /// <summary>Kiviin osumisten laskuri.</summary>
        private IntMeter _kiviOsumat;
        
        /// <summary>Lista aktiivisista putoavista taloista ja kivistä.</summary>
        private List<PhysicsObject> _putoavatEsineet = new List<PhysicsObject>();
        
        /// <summary>Ruudulla näkyvä pisteetaulu.</summary>
        private Label _pisteNaytto;

        /// <summary>onko peli vielä käynnissä.</summary>
        private bool _peliKaynnissa = true;

        /// <summary>
        /// Tästä alkaa peli ja käynnistyy laskun tekevät jutut
        /// </summary>
        public override void Begin()
        {
            
            LuoKenttä();
            LisaaMittarit();
            AsetaOhjaimet();
            KaynnistaPutoaminen();
        }
/// <summary>
/// Pelikentän ja reunojen ja itse korin luominen tulee tähän + fiksattu korin valuminen törmäystenignooraamiskomennolla.
/// </summary>

private void LuoKenttä()
{
    Level.Background.Color = Color.SkyBlue;
    Level.CreateLeftBorder();
    Level.CreateRightBorder();
    Level.CreateTopBorder();

        kori = new PhysicsObject(KorinLeveys, KorinKorkeus);
        kori.Shape = Shape.Rectangle;
        kori.Color = Color.Brown;
        kori.X = 0.0;
        kori.Y = Level.Bottom + KorinReunaMarginaali;
        kori.IgnoresGravity = true;
        kori.MomentOfInertia = Double.PositiveInfinity;
        kori.IgnoresCollisionResponse = true;
        Add(kori);

        AddCollisionHandler(kori, KasitteleKoriTormays);
        Camera.ZoomToLevel();
    }


    /// <summary>
    /// Luo piste- ja osumalaskurit sekä pistenäytön.
    /// </summary>
    private void LisaaMittarit()
    {
        _pisteet = new IntMeter(0);
        _pisteNaytto = new Label();
        _pisteNaytto.BindTo(_pisteet);
        _pisteNaytto.Title = HaeArvonimi(0) + ": ";
        _pisteNaytto.X = Screen.Left + 120.0;
        _pisteNaytto.Y = Screen.Top - 40.0;
        _pisteNaytto.TextColor = Color.Black;
        Add(_pisteNaytto);

        _kiviOsumat = new IntMeter(0);
        _kiviOsumat.MaxValue = MaxKiviOsumat;
        _kiviOsumat.UpperLimit += PeliPaattyi;
    }


    /// <summary>
    /// Käynnistää ajastimen putoavien talojen ja kivien luomiseksi.
    /// </summary>
    private void KaynnistaPutoaminen()
    {
        Timer pudotusAjastin = new Timer();
        pudotusAjastin.Interval = PudotusVali;
        pudotusAjastin.Timeout += LuoPutoavaKohde;
        pudotusAjastin.Start();
    }


    /// <summary>
    /// Luo uuden talon tai kiven kentän yläreunaan ja lisää sen listaan.
    /// </summary>
    private void LuoPutoavaKohde()
    {
        if (!_peliKaynnissa)
        {
            return;
        }

        bool onTalo = RandomGen.NextDouble(0.0, 1.0) < TalonTodennakoisyys;
        PhysicsObject kohde = new PhysicsObject(EsineenKoko, EsineenKoko);
        kohde.Shape = onTalo ? Shape.Rectangle : Shape.Circle;
        kohde.Color = onTalo ? Color.Red : Color.DarkGray;
        kohde.Tag = onTalo ? "talo" : "kivi";
        kohde.X = RandomGen.NextDouble(Level.Left + EsineenKoko, Level.Right - EsineenKoko);
        kohde.Y = Level.Top - EsineenKoko / 2.0;
        kohde.IgnoresGravity = true;
        kohde.Velocity = new Vector(0.0, PutoamisNopeus);
        Add(kohde);
        _putoavatEsineet.Add(kohde);
    }


    /// <summary>
    /// Käsittelee korin ja putoavan esineen välisen törmäyksen.
    /// </summary>
    /// <param name="tormaavaKori">Pelaajan kori.</param>
    /// <param name="kohde">Kohde, johon kori osui.</param>
    private void KasitteleKoriTormays(PhysicsObject tormaavaKori, PhysicsObject kohde)
    {
        if (!_peliKaynnissa)
        {
            return;
        }

        string tag = kohde.Tag as string;
        if (tag == "talo")
        {
            _pisteet.Value += TalostaPisteita;
            PoistaEsine(kohde);
            PaivitaTitteli();
        }
        else if (tag == "kivi")
        {
            _pisteet.Value = Math.Max(0, _pisteet.Value - KivestaMiinusta);
            _kiviOsumat.Value += 1;
            PoistaEsine(kohde);
            PaivitaTitteli();
        }
    }


    /// <summary>
    /// Poistaa esineen kentältä ja aktiivisten esineiden listasta.
    /// </summary>
    /// <param name="esine">Poistettava olio.</param>
    private void PoistaEsine(PhysicsObject esine)
    {
        _putoavatEsineet.Remove(esine);
        esine.Destroy();
    }


    /// <summary>
    /// Palauttaa pelaajan arvonimen annetun pistemäärän perusteella.
    /// </summary>
    /// <param name="nykyisetPisteet">Pelaajan nykyinen pistemäärä.</param>
    /// <returns>Arvonimi merkkijonona.</returns>
    private string HaeArvonimi(int nykyisetPisteet)
    {
        if (nykyisetPisteet >= PormestariRaja)
        {
            return "Pormestari";
        }

        if (nykyisetPisteet >= KylanbossRaja)
        {
            return "Kylanboss";
        }

        return "Kylalainen";
    }


    /// <summary>
    /// Päivittää pistenäytön otsikon vastaamaan nykyistä pistemäärää. ja tarkistaa onko vielä voittanut eli päätynyt pormestariksi asti
    /// </summary>
    private void PaivitaTitteli()
    {
        _pisteNaytto.Title = HaeArvonimi(_pisteet.Value) + ": ";
        if (_pisteet.Value >= PormestariRaja)
        {
            LopetaPeli("VOITIT!! OLET NYT PORMESTARI!!");
        }
    }

    
    /// <summary>
    /// Pysäyttää pelin ja näyttää Game Over -viestin. 
    /// </summary>
    private void PeliPaattyi()
    {
        LopetaPeli("GAME OVER - " + MaxKiviOsumat + " iskua kiveen!");
    }
    /// <summary>
    /// Pysäyttää pelin ja antaa voittoviestin pääsit pormestariksi!.
    /// </summary>
    /// <param name="OLET NYT PORMESTARI!">Pelaajalle näytettävä lopetusviesti.</param>
    private void LopetaPeli(string viesti)
    {

    _peliKaynnissa = false;
        kori.Velocity = Vector.Zero;
        foreach (PhysicsObject esine in _putoavatEsineet)
        {
            esine.Velocity = Vector.Zero;
            
        }

        Label tilaNaytto = new Label(viesti);
        tilaNaytto.TextColor = Color.White;
        tilaNaytto.Color = Color.Black;
        Add(tilaNaytto);
    }


    /// <summary>
    /// Pitää korin kentän sisällä ja siivoaa alareunan ohi pudonneet esineet.
    /// </summary>
    /// <param name="time">Kulunut peliaika.</param>
    protected override void Update(Time time)
    {
        if (kori.Left < Level.Left)
        {
            kori.Left = Level.Left;
            if (kori.Velocity.X < 0)
            {
                kori.Velocity = new Vector(0.0, kori.Velocity.Y);
            }
        }
        else if (kori.Right > Level.Right)
        {
            kori.Right = Level.Right;
            if (kori.Velocity.X > 0)
            {
                kori.Velocity = new Vector(0.0, kori.Velocity.Y);
            }
        }

        // Kuljetaan lista lopusta alkuun, jotta alkioiden poistaminen onnistuu
        for (int i = _putoavatEsineet.Count - 1; i >= 0; i--)
        {
            PhysicsObject esine = _putoavatEsineet[i];
            if (esine.Top < Level.Bottom)
            {
                PoistaEsine(esine);
            }
        }

        base.Update(time);
    }


    /// <summary>
    /// Määrittää näppäimistö- ja ohjainkuuntelijat.
    /// </summary>
    private void AsetaOhjaimet()
    {
        Keyboard.Listen(Key.Left, ButtonState.Down, AsetaVaakaNopeus, "Liikuta koria vasemmalle", -KorinNopeus);
        Keyboard.Listen(Key.Left, ButtonState.Released, AsetaVaakaNopeus, null, 0.0);
        Keyboard.Listen(Key.Right, ButtonState.Down, AsetaVaakaNopeus, "Liikuta koria oikealle", KorinNopeus);
        Keyboard.Listen(Key.Right, ButtonState.Released, AsetaVaakaNopeus, null, 0.0);

        Keyboard.Listen(Key.F1, ButtonState.Pressed, ShowControlHelp, "Nayta ohjeet");
        Keyboard.Listen(Key.Escape, ButtonState.Pressed, ConfirmExit, "Lopeta peli");

        ControllerOne.Listen(Button.DPadLeft, ButtonState.Down, AsetaVaakaNopeus, "Liikuta koria vasemmalle", -KorinNopeus);
        ControllerOne.Listen(Button.DPadLeft, ButtonState.Released, AsetaVaakaNopeus, null, 0.0);
        ControllerOne.Listen(Button.DPadRight, ButtonState.Down, AsetaVaakaNopeus, "Liikuta koria oikealle", KorinNopeus);
        ControllerOne.Listen(Button.DPadRight, ButtonState.Released, AsetaVaakaNopeus, null, 0.0);
        ControllerOne.Listen(Button.Back, ButtonState.Pressed, ConfirmExit, "Lopeta peli");
    }


    /// <summary>
    /// Asettaa korin vaakasuuntaisen nopeuden, jos peli on käynnissä.
    /// </summary>
    /// <param name="nopeusX">Vaakanopeus pikseleinä sekunnissa.</param>
    private void AsetaVaakaNopeus(double nopeusX)
    {
        if (!_peliKaynnissa)
        {
            return;
        }

        kori.Velocity = new Vector(nopeusX, 0.0);
    }
}
       