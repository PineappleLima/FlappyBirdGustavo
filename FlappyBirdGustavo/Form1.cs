using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FlappyBirdGustavo
{
    public partial class Form1 : Form
    {
        const int AlturaChao = 54;
        const int LarguraTubo = 72;
        const int EspacoTubos = 180;
        const int VelocidadeTubos = 4;

        int birdX = 150;
        int birdY = 250;
        int birdWidth = 48;
        int birdHeight = 36;

        float velocidadeY = 0;
        float gravidade = 0.48f;
        float forcaSalto = -8.5f;

        int pontuacao = 0;
        int melhorPontuacao = 0;
        int intervaloTubos = 0;
        bool gameOver = false;
        bool pausado = false;
        bool novoRecorde = false;
        int efeitoPontuacao = 0;
        int efeitoX = 0;
        int efeitoY = 0;

        readonly string ficheiroRecorde = Path.Combine(
            Application.UserAppDataPath,
            "recorde_flappy_sense.txt"
        );

        float distanciaAtual = 20;
        float distanciaMinima = 5;
        float distanciaMaxima = 40;
        float suavidade = 0.20f;

        bool sensorLigado = false;

        int animacao = 0;
        int movimentoChao = 0;

        Random random = new Random();
        Timer temporizador = new Timer();
        SerialPort portaSerial;

        List<Tubo> tubos = new List<Tubo>();

        readonly Color corCeu = Color.FromArgb(102, 195, 245);
        readonly Color corVerde = Color.FromArgb(78, 190, 65);
        readonly Color corVerdeClaro = Color.FromArgb(135, 230, 90);
        readonly Color corVerdeEscuro = Color.FromArgb(34, 112, 48);
        readonly Color corTerra = Color.FromArgb(185, 119, 62);

        public class Tubo
        {
            public Rectangle Superior;
            public Rectangle Inferior;
            public bool Pontuado;
        }

        public Form1()
        {
            InitializeComponent();

            Text = "Flappy Sense | 8-Bit Edition";
            StartPosition = FormStartPosition.CenterScreen;
            CarregarRecorde();

            PropertyInfo doubleBuffered = typeof(Panel).GetProperty(
                "DoubleBuffered",
                BindingFlags.Instance | BindingFlags.NonPublic
            );

            if (doubleBuffered != null)
            {
                doubleBuffered.SetValue(pnlJogo, true, null);
            }

            pnlJogo.Paint += pnlJogo_Paint;
            pnlJogo.BackColor = corCeu;

            pnlMenu.Dock = DockStyle.Fill;
            pnlJogo.Dock = DockStyle.Fill;

            pnlMenu.Controls.Add(lblTitulo);
            pnlMenu.Controls.Add(lblPorta);
            pnlMenu.Controls.Add(cmbPortas);
            pnlMenu.Controls.Add(btnAtualizar);
            pnlMenu.Controls.Add(btnConectar);
            pnlMenu.Controls.Add(lblEstado);
            pnlMenu.Controls.Add(btnJogar);

            pnlMenu.Visible = true;
            pnlJogo.Visible = false;
            pnlMenu.BringToFront();

            AplicarEstiloMenu();
            OrganizarMenu();

            pnlMenu.Resize += (s, e) => OrganizarMenu();

            btnJogar.Click += btnJogar_Click;
            btnAtualizar.Click += btnAtualizar_Click;
            btnConectar.Click += btnConectar_Click;

            temporizador.Interval = 20;
            temporizador.Tick += Temporizador_Tick;

            KeyPreview = true;
            KeyDown += Form1_KeyDown;
            FormClosing += Form1_FormClosing;

            AtualizarPortas();
        }

        private void AplicarEstiloMenu()
        {
            lblTitulo.Text = "FLAPPY SENSE";
            lblTitulo.BackColor = Color.Transparent;
            lblTitulo.ForeColor = Color.White;
            lblTitulo.Font = new Font("Consolas", 28, FontStyle.Bold);
            lblTitulo.TextAlign = ContentAlignment.MiddleCenter;

            lblPorta.Text = "PORTA DO ARDUINO";
            lblPorta.BackColor = Color.Transparent;
            lblPorta.ForeColor = Color.White;
            lblPorta.Font = new Font("Consolas", 10, FontStyle.Bold);
            lblPorta.TextAlign = ContentAlignment.MiddleCenter;

            lblEstado.BackColor = Color.Transparent;
            lblEstado.ForeColor = Color.White;
            lblEstado.Font = new Font("Consolas", 9, FontStyle.Bold);
            lblEstado.TextAlign = ContentAlignment.MiddleCenter;

            cmbPortas.Font = new Font("Consolas", 10, FontStyle.Bold);
            cmbPortas.BackColor = Color.FromArgb(235, 245, 255);
            cmbPortas.ForeColor = Color.FromArgb(20, 45, 75);
            cmbPortas.FlatStyle = FlatStyle.Flat;
            cmbPortas.DropDownStyle = ComboBoxStyle.DropDownList;

            EstilizarBotao(btnAtualizar, "ATUALIZAR", Color.FromArgb(35, 75, 115), Color.White);
            EstilizarBotao(btnConectar, "CONECTAR", Color.FromArgb(35, 75, 115), Color.White);
            EstilizarBotao(btnJogar, "JOGAR", Color.FromArgb(255, 205, 55), Color.FromArgb(45, 55, 65));
        }

        private void EstilizarBotao(Button botao, string texto, Color fundo, Color textoCor)
        {
            botao.Text = texto;
            botao.Font = new Font("Consolas", 10, FontStyle.Bold);
            botao.BackColor = fundo;
            botao.ForeColor = textoCor;
            botao.FlatStyle = FlatStyle.Flat;
            botao.FlatAppearance.BorderSize = 2;
            botao.FlatAppearance.BorderColor = Color.FromArgb(20, 35, 60);
            botao.FlatAppearance.MouseOverBackColor = Color.FromArgb(100, 180, 220);
            botao.FlatAppearance.MouseDownBackColor = Color.FromArgb(225, 165, 40);
            botao.Cursor = Cursors.Hand;
        }

        private void OrganizarMenu()
        {
            int centro = pnlMenu.Width / 2;
            int topo = Math.Max(15, (pnlMenu.Height - 510) / 2);

            lblTitulo.SetBounds(centro - 230, topo + 35, 460, 75);
            lblPorta.SetBounds(centro - 140, topo + 195, 280, 28);
            cmbPortas.SetBounds(centro - 140, topo + 230, 280, 36);
            btnAtualizar.SetBounds(centro - 140, topo + 280, 132, 38);
            btnConectar.SetBounds(centro + 8, topo + 280, 132, 38);
            lblEstado.SetBounds(centro - 150, topo + 330, 300, 28);
            btnJogar.SetBounds(centro - 140, topo + 385, 280, 58);

            lblTitulo.BringToFront();
            lblPorta.BringToFront();
            cmbPortas.BringToFront();
            btnAtualizar.BringToFront();
            btnConectar.BringToFront();
            lblEstado.BringToFront();
            btnJogar.BringToFront();
        }

        private void AtualizarPortas()
        {
            string portaSelecionada = cmbPortas.SelectedItem as string;

            cmbPortas.Items.Clear();

            string[] portas = SerialPort.GetPortNames();
            Array.Sort(portas);

            foreach (string porta in portas)
            {
                cmbPortas.Items.Add(porta);
            }

            if (portaSelecionada != null && cmbPortas.Items.Contains(portaSelecionada))
            {
                cmbPortas.SelectedItem = portaSelecionada;
            }
            else if (cmbPortas.Items.Count > 0)
            {
                cmbPortas.SelectedIndex = 0;
            }

            if (cmbPortas.Items.Count == 0)
            {
                lblEstado.Text = "NENHUMA PORTA ENCONTRADA";
            }
            else if (portaSerial == null || !portaSerial.IsOpen)
            {
                lblEstado.Text = "ARDUINO DESLIGADO";
            }
        }

        private void btnAtualizar_Click(object sender, EventArgs e)
        {
            AtualizarPortas();
        }

        private void btnConectar_Click(object sender, EventArgs e)
        {
            if (portaSerial != null && portaSerial.IsOpen)
            {
                try
                {
                    portaSerial.DataReceived -= PortaSerial_DataReceived;
                    portaSerial.Close();
                    portaSerial.Dispose();
                    portaSerial = null;

                    sensorLigado = false;
                    btnConectar.Text = "CONECTAR";
                    btnConectar.BackColor = Color.FromArgb(35, 75, 115);
                    lblEstado.ForeColor = Color.FromArgb(255, 220, 95);
                    lblEstado.Text = "ARDUINO DESLIGADO";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro ao desligar: " + ex.Message);
                }

                return;
            }

            if (cmbPortas.SelectedItem == null)
            {
                MessageBox.Show("Seleciona primeiro uma porta COM.");
                return;
            }

            try
            {
                portaSerial = new SerialPort(cmbPortas.SelectedItem.ToString(), 9600);
                portaSerial.NewLine = "\n";
                portaSerial.DataReceived += PortaSerial_DataReceived;
                portaSerial.Open();

                sensorLigado = true;
                btnConectar.Text = "DESLIGAR";
                btnConectar.BackColor = Color.FromArgb(65, 145, 65);
                lblEstado.ForeColor = Color.FromArgb(145, 255, 125);
                lblEstado.Text = "ARDUINO CONECTADO!";
            }
            catch (Exception ex)
            {
                sensorLigado = false;

                if (portaSerial != null)
                {
                    try
                    {
                        if (portaSerial.IsOpen)
                            portaSerial.Close();
                        portaSerial.Dispose();
                    }
                    catch
                    {
                    }

                    portaSerial = null;
                }

                MessageBox.Show("Não foi possível ligar ao Arduino.\n\n" + ex.Message);
                lblEstado.ForeColor = Color.FromArgb(255, 135, 115);
                lblEstado.Text = "ERRO NA LIGACAO";
                btnConectar.Text = "CONECTAR";
                btnConectar.BackColor = Color.FromArgb(35, 75, 115);
            }
        }

        private void PortaSerial_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            SerialPort porta = sender as SerialPort;

            if (porta == null)
                return;

            try
            {
                string valor = porta.ReadLine().Trim();
                float distancia;

                if (float.TryParse(
                    valor,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out distancia))
                {
                    if (distancia >= distanciaMinima && distancia <= distanciaMaxima)
                    {
                        distanciaAtual = distancia;
                    }
                }
            }
            catch
            {
            }
        }

        private void btnJogar_Click(object sender, EventArgs e)
        {
            pnlMenu.Visible = false;
            pnlJogo.Visible = true;
            pnlJogo.BringToFront();

            PrepararJogo();
            temporizador.Start();
            pnlJogo.Invalidate();
            Focus();
        }

        private void PrepararJogo()
        {
            birdX = Math.Max(90, pnlJogo.Width / 5);
            birdY = pnlJogo.Height / 2;
            velocidadeY = 0;
            pontuacao = 0;
            intervaloTubos = 0;
            tubos.Clear();
            gameOver = false;
            pausado = false;
            novoRecorde = false;
            efeitoPontuacao = 0;
            animacao = 0;
            movimentoChao = 0;
        }

        private void CriarTubo()
        {
            int alturaMaxima = pnlJogo.Height - AlturaChao - EspacoTubos - 80;
            alturaMaxima = Math.Max(140, alturaMaxima);

            int altura = random.Next(80, alturaMaxima);
            int alturaInferior = pnlJogo.Height - AlturaChao - altura - EspacoTubos;

            Tubo tubo = new Tubo();
            tubo.Superior = new Rectangle(pnlJogo.Width + 8, 0, LarguraTubo, altura);
            tubo.Inferior = new Rectangle(
                pnlJogo.Width + 8,
                altura + EspacoTubos,
                LarguraTubo,
                Math.Max(0, alturaInferior)
            );
            tubo.Pontuado = false;

            tubos.Add(tubo);
        }

        private void Temporizador_Tick(object sender, EventArgs e)
        {
            if (gameOver || pausado)
                return;

            animacao++;
            if (efeitoPontuacao > 0)
            {
                efeitoPontuacao--;
                efeitoY--;
            }

            movimentoChao = (movimentoChao + VelocidadeTubos) % 32;

            if (sensorLigado)
            {
                float distanciaLimitada = Math.Max(
                    distanciaMinima,
                    Math.Min(distanciaMaxima, distanciaAtual)
                );

                float proporcao =
                    (distanciaLimitada - distanciaMinima) /
                    (distanciaMaxima - distanciaMinima);

                int posicaoMaxima = pnlJogo.Height - birdHeight - AlturaChao - 10;
                int posicaoDesejada = 12 +
                    (int)(proporcao * (posicaoMaxima - 12));

                birdY += (int)((posicaoDesejada - birdY) * suavidade);
                velocidadeY = 0;
            }
            else
            {
                velocidadeY += gravidade;
                birdY += (int)velocidadeY;
            }

            if (birdY < 0 || birdY + birdHeight > pnlJogo.Height - AlturaChao)
            {
                TerminarJogo();
                return;
            }

            intervaloTubos++;

            if (intervaloTubos >= 95)
            {
                CriarTubo();
                intervaloTubos = 0;
            }

            Rectangle passaro = new Rectangle(
                birdX + 5,
                birdY + 5,
                birdWidth - 14,
                birdHeight - 12
            );

            for (int i = tubos.Count - 1; i >= 0; i--)
            {
                tubos[i].Superior.X -= VelocidadeTubos;
                tubos[i].Inferior.X -= VelocidadeTubos;

                Rectangle tampaSuperior = new Rectangle(
                    tubos[i].Superior.X - 5,
                    tubos[i].Superior.Bottom - 24,
                    tubos[i].Superior.Width + 10,
                    26
                );

                Rectangle tampaInferior = new Rectangle(
                    tubos[i].Inferior.X - 5,
                    tubos[i].Inferior.Y - 2,
                    tubos[i].Inferior.Width + 10,
                    26
                );

                if (passaro.IntersectsWith(tubos[i].Superior) ||
                    passaro.IntersectsWith(tubos[i].Inferior) ||
                    passaro.IntersectsWith(tampaSuperior) ||
                    passaro.IntersectsWith(tampaInferior))
                {
                    TerminarJogo();
                    return;
                }

                if (!tubos[i].Pontuado && tubos[i].Superior.Right < birdX)
                {
                    pontuacao++;
                    efeitoPontuacao = 30;
                    efeitoX = birdX + 24;
                    efeitoY = birdY - 8;
                    tubos[i].Pontuado = true;
                }

                if (tubos[i].Superior.Right < -10)
                {
                    tubos.RemoveAt(i);
                }
            }

            pnlJogo.Invalidate();
        }

        private void TerminarJogo()
        {
            gameOver = true;
            pausado = false;
            temporizador.Stop();

            if (pontuacao > melhorPontuacao)
            {
                melhorPontuacao = pontuacao;
                novoRecorde = true;
                GuardarRecorde();
            }
            else
            {
                novoRecorde = false;
            }

            pnlJogo.Invalidate();
        }

        private void CarregarRecorde()
        {
            try
            {
                if (File.Exists(ficheiroRecorde))
                {
                    int valor;

                    if (int.TryParse(
                        File.ReadAllText(ficheiroRecorde).Trim(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out valor))
                    {
                        melhorPontuacao = Math.Max(0, valor);
                    }
                }
            }
            catch
            {
                melhorPontuacao = 0;
            }
        }

        private void GuardarRecorde()
        {
            try
            {
                Directory.CreateDirectory(Application.UserAppDataPath);
                File.WriteAllText(
                    ficheiroRecorde,
                    melhorPontuacao.ToString(CultureInfo.InvariantCulture)
                );
            }
            catch
            {
            }
        }

        private void ReiniciarJogo()
        {
            PrepararJogo();
            temporizador.Start();
            pnlJogo.Invalidate();
        }

        private void VoltarAoMenu()
        {
            temporizador.Stop();
            gameOver = false;
            pausado = false;
            tubos.Clear();

            birdY = pnlJogo.Height / 2;
            velocidadeY = 0;
            pontuacao = 0;
            intervaloTubos = 0;

            pnlJogo.Visible = false;
            pnlMenu.Visible = true;
            pnlMenu.BringToFront();
            pnlMenu.Invalidate();
            Focus();
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (!pnlJogo.Visible)
                return;

            if (e.KeyCode == Keys.P && !gameOver)
            {
                pausado = !pausado;

                if (pausado)
                    temporizador.Stop();
                else
                    temporizador.Start();

                pnlJogo.Invalidate();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Space)
            {
                if (gameOver)
                {
                    ReiniciarJogo();
                }
                else if (!pausado && !sensorLigado)
                {
                    velocidadeY = forcaSalto;
                }

                e.Handled = true;
            }

            if (e.KeyCode == Keys.Escape && (gameOver || pausado))
            {
                VoltarAoMenu();
                e.Handled = true;
            }
        }

        private void DesenharBloco(Graphics g, Color cor, int x, int y, int largura, int altura)
        {
            if (largura <= 0 || altura <= 0)
                return;

            using (SolidBrush pincel = new SolidBrush(cor))
            {
                g.FillRectangle(pincel, x, y, largura, altura);
            }
        }

        private void DesenharNuvem(Graphics g, int x, int y, int escala)
        {
            Color branco = Color.FromArgb(248, 252, 255);
            Color sombra = Color.FromArgb(215, 239, 250);

            DesenharBloco(g, sombra, x + 8 * escala, y + 16 * escala, 64 * escala, 16 * escala);
            DesenharBloco(g, branco, x + 16 * escala, y + 8 * escala, 32 * escala, 16 * escala);
            DesenharBloco(g, branco, x + 32 * escala, y, 32 * escala, 24 * escala);
            DesenharBloco(g, branco, x, y + 16 * escala, 80 * escala, 16 * escala);
            DesenharBloco(g, branco, x + 8 * escala, y + 32 * escala, 64 * escala, 8 * escala);
        }

        private int PosicaoNuvem(int posicaoInicial, int velocidade)
        {
            int larguraMundo = pnlJogo.Width + 180;
            int x = (posicaoInicial - animacao / velocidade) % larguraMundo;

            if (x < -100)
                x += larguraMundo;

            return x;
        }

        private void DesenharMontanha(Graphics g, int x, int baseY, int escala, Color cor, int[] alturas)
        {
            for (int i = 0; i < alturas.Length; i++)
            {
                int y = baseY - alturas[i] * escala;
                DesenharBloco(g, cor, x + i * escala, y, escala, pnlJogo.Height - AlturaChao - y);
            }
        }

        private void DesenharCenario(Graphics g)
        {
            g.Clear(corCeu);

            int largura = pnlJogo.Width;
            int altura = pnlJogo.Height;
            int linhaChao = altura - AlturaChao;

            DesenharBloco(g, Color.FromArgb(255, 224, 105), largura - 125, 65, 58, 58);
            DesenharBloco(g, Color.FromArgb(255, 241, 160), largura - 117, 73, 42, 42);
            DesenharBloco(g, Color.FromArgb(255, 224, 105), largura - 133, 85, 8, 20);
            DesenharBloco(g, Color.FromArgb(255, 224, 105), largura - 67, 85, 8, 20);
            DesenharBloco(g, Color.FromArgb(255, 224, 105), largura - 105, 49, 20, 8);
            DesenharBloco(g, Color.FromArgb(255, 224, 105), largura - 105, 131, 20, 8);

            DesenharNuvem(g, PosicaoNuvem(70, 4), 105, 1);
            DesenharNuvem(g, PosicaoNuvem(370, 6), 165, 1);
            DesenharNuvem(g, PosicaoNuvem(650, 5), 90, 1);

            int[] montanhaDistante = { 1, 2, 3, 4, 5, 4, 3, 2, 1, 2, 3, 4, 3, 2, 1, 2, 3, 4, 3, 2, 1, 2, 3, 2, 1, 2 };
            int[] montanhaPerto = { 1, 2, 3, 4, 3, 2, 1, 2, 3, 4, 5, 4, 3, 2, 1, 2, 3, 4, 3, 2, 1, 2, 3, 4, 3, 2 };

            DesenharMontanha(g, -10, linhaChao + 8, 20, Color.FromArgb(117, 194, 133), montanhaDistante);
            DesenharMontanha(g, 250, linhaChao + 10, 20, Color.FromArgb(91, 177, 105), montanhaPerto);
            DesenharMontanha(g, 610, linhaChao + 8, 20, Color.FromArgb(117, 194, 133), montanhaDistante);

            DesenharBloco(g, Color.FromArgb(93, 180, 65), 0, linhaChao - 4, largura, 12);
            DesenharBloco(g, Color.FromArgb(55, 145, 55), 0, linhaChao + 8, largura, 5);
            DesenharBloco(g, corTerra, 0, linhaChao + 13, largura, AlturaChao - 13);

            for (int x = -movimentoChao; x < largura + 32; x += 32)
            {
                DesenharBloco(g, Color.FromArgb(145, 88, 48), x, linhaChao + 19, 16, 8);
                DesenharBloco(g, Color.FromArgb(215, 151, 83), x + 16, linhaChao + 27, 16, 8);
                DesenharBloco(g, Color.FromArgb(155, 96, 52), x + 8, linhaChao + 39, 8, 7);
            }

            DesenharBloco(g, Color.FromArgb(255, 221, 135), 0, linhaChao + 13, largura, 3);
        }

        private void DesenharTubo(Graphics g, Rectangle tubo, bool superior)
        {
            if (tubo.Height <= 0)
                return;

            DesenharBloco(g, Color.FromArgb(22, 75, 38), tubo.X, tubo.Y, tubo.Width, tubo.Height);
            DesenharBloco(g, corVerde, tubo.X + 4, tubo.Y + 2, tubo.Width - 8, Math.Max(0, tubo.Height - 4));
            DesenharBloco(g, corVerdeClaro, tubo.X + 9, tubo.Y + 2, 10, Math.Max(0, tubo.Height - 4));
            DesenharBloco(g, Color.FromArgb(49, 145, 57), tubo.X + tubo.Width - 15, tubo.Y + 2, 9, Math.Max(0, tubo.Height - 4));

            int alturaTampa = 22;
            int tampaY = superior ? tubo.Bottom - alturaTampa : tubo.Y;

            DesenharBloco(g, Color.FromArgb(22, 75, 38), tubo.X - 5, tampaY - 2, tubo.Width + 10, alturaTampa + 4);
            DesenharBloco(g, corVerde, tubo.X - 2, tampaY, tubo.Width + 4, alturaTampa);
            DesenharBloco(g, corVerdeClaro, tubo.X + 4, tampaY + 3, 12, alturaTampa - 6);
            DesenharBloco(g, Color.FromArgb(49, 145, 57), tubo.X + tubo.Width - 10, tampaY + 3, 8, alturaTampa - 6);
            DesenharBloco(g, Color.FromArgb(175, 245, 115), tubo.X + 2, tampaY + 2, tubo.Width - 4, 4);
        }

        private void DesenharPassaro(Graphics g)
        {
            int x = birdX;
            int y = birdY;

            Color amarelo = Color.FromArgb(255, 218, 55);
            Color amareloClaro = Color.FromArgb(255, 239, 115);
            Color amareloEscuro = Color.FromArgb(208, 145, 35);
            Color laranja = Color.FromArgb(255, 137, 35);
            int faseAsa = (animacao / 5) % 3;

            DesenharBloco(g, Color.FromArgb(55, 90, 105), x + 8, y + 29, 27, 4);

            DesenharBloco(g, Color.FromArgb(38, 48, 55), x + 3, y + 5, 35, 24);
            DesenharBloco(g, amareloEscuro, x + 5, y + 5, 31, 23);
            DesenharBloco(g, amarelo, x + 5, y + 3, 29, 23);
            DesenharBloco(g, amareloClaro, x + 10, y + 5, 13, 5);

            if (faseAsa == 0)
            {
                DesenharBloco(g, Color.FromArgb(38, 48, 55), x + 5, y + 15, 19, 12);
                DesenharBloco(g, amareloEscuro, x + 7, y + 16, 15, 9);
                DesenharBloco(g, amarelo, x + 8, y + 14, 13, 8);
            }
            else if (faseAsa == 1)
            {
                DesenharBloco(g, Color.FromArgb(38, 48, 55), x + 5, y + 10, 19, 13);
                DesenharBloco(g, amareloEscuro, x + 7, y + 11, 15, 9);
                DesenharBloco(g, amarelo, x + 8, y + 9, 13, 8);
            }
            else
            {
                DesenharBloco(g, Color.FromArgb(38, 48, 55), x + 5, y + 19, 19, 10);
                DesenharBloco(g, amareloEscuro, x + 7, y + 20, 15, 7);
                DesenharBloco(g, amarelo, x + 8, y + 18, 13, 7);
            }

            DesenharBloco(g, Color.White, x + 25, y + 6, 10, 11);
            DesenharBloco(g, Color.FromArgb(25, 35, 45), x + 30, y + 9, 4, 5);
            DesenharBloco(g, Color.White, x + 31, y + 9, 1, 1);

            DesenharBloco(g, Color.FromArgb(38, 48, 55), x + 33, y + 16, 13, 9);
            DesenharBloco(g, laranja, x + 35, y + 17, 10, 5);
            DesenharBloco(g, Color.FromArgb(220, 85, 25), x + 38, y + 22, 7, 3);

            DesenharBloco(g, amareloEscuro, x + 12, y + 28, 4, 4);
            DesenharBloco(g, amareloEscuro, x + 27, y + 28, 4, 4);
            DesenharBloco(g, laranja, x + 9, y + 31, 9, 3);
            DesenharBloco(g, laranja, x + 24, y + 31, 9, 3);
        }

        private void DesenharMoldura(Graphics g, int x, int y, int largura, int altura, Color contorno, Color interior)
        {
            DesenharBloco(g, Color.FromArgb(18, 35, 58), x, y, largura, altura);
            DesenharBloco(g, contorno, x + 3, y + 3, largura - 6, altura - 6);
            DesenharBloco(g, interior, x + 6, y + 6, largura - 12, altura - 12);
        }

        private void DesenharEfeitoPontuacao(Graphics g)
        {
            if (efeitoPontuacao <= 0)
                return;

            using (Font fonte = new Font("Consolas", 15, FontStyle.Bold))
            {
                g.DrawString("+1", fonte, Brushes.Gold, efeitoX, efeitoY);
            }
        }

        private void DesenharHud(Graphics g)
        {
            using (Font fontePequena = new Font("Consolas", 9, FontStyle.Bold))
            using (Font fontePontuacao = new Font("Consolas", 22, FontStyle.Bold))
            {
                DesenharMoldura(g, 14, 16, 172, 42, Color.FromArgb(88, 166, 211), Color.FromArgb(32, 76, 111));
                g.DrawString("FLAPPY SENSE", fontePequena, Brushes.White, 27, 29);

                Color contornoPontuacao = efeitoPontuacao > 0
                    ? Color.FromArgb(255, 245, 145)
                    : Color.FromArgb(255, 226, 105);

                DesenharMoldura(g, pnlJogo.Width / 2 - 65, 12, 130, 62, contornoPontuacao, Color.FromArgb(35, 68, 100));

                string texto = pontuacao.ToString();
                SizeF tamanho = g.MeasureString(texto, fontePontuacao);
                g.DrawString(texto, fontePontuacao, Brushes.White, pnlJogo.Width / 2 - tamanho.Width / 2, 22);

                DesenharMoldura(g, pnlJogo.Width - 145, 16, 131, 42, Color.FromArgb(88, 166, 211), Color.FromArgb(32, 76, 111));
                g.DrawString("BEST " + melhorPontuacao, fontePequena, Brushes.White, pnlJogo.Width - 132, 29);

                Color estadoCor = sensorLigado ? Color.FromArgb(125, 245, 100) : Color.FromArgb(255, 220, 95);
                string estado = sensorLigado ? "SENSOR ON" : "TECLADO";
                DesenharBloco(g, Color.FromArgb(25, 55, 75), pnlJogo.Width - 132, pnlJogo.Height - AlturaChao - 31, 116, 22);
                DesenharBloco(g, estadoCor, pnlJogo.Width - 125, pnlJogo.Height - AlturaChao - 24, 8, 8);
                g.DrawString(estado, fontePequena, Brushes.White, pnlJogo.Width - 112, pnlJogo.Height - AlturaChao - 27);

                string instrucao = sensorLigado
                    ? "MAO: SUBIR / DESCER   |   P: PAUSA"
                    : "SPACE: VOAR   |   P: PAUSA";

                g.DrawString(
                    instrucao,
                    fontePequena,
                    Brushes.White,
                    18,
                    pnlJogo.Height - AlturaChao - 26
                );
            }
        }

        private void DesenharGameOver(Graphics g)
        {
            using (SolidBrush escurecer = new SolidBrush(Color.FromArgb(175, 10, 24, 42)))
            {
                g.FillRectangle(escurecer, 0, 0, pnlJogo.Width, pnlJogo.Height);
            }

            int centroX = pnlJogo.Width / 2;
            int centroY = pnlJogo.Height / 2;
            int x = centroX - 190;
            int y = centroY - 135;

            DesenharMoldura(g, x, y, 380, 270, Color.FromArgb(255, 213, 72), Color.FromArgb(25, 48, 75));

            using (Font titulo = new Font("Consolas", 30, FontStyle.Bold))
            using (Font legenda = new Font("Consolas", 10, FontStyle.Bold))
            using (Font numero = new Font("Consolas", 27, FontStyle.Bold))
            {
                string textoTitulo = "GAME OVER";
                SizeF tamanhoTitulo = g.MeasureString(textoTitulo, titulo);
                g.DrawString(textoTitulo, titulo, Brushes.Orange, centroX - tamanhoTitulo.Width / 2, y + 25);

                g.DrawString("PONTUACAO", legenda, Brushes.LightBlue, centroX - 43, y + 93);

                string textoPontos = pontuacao.ToString();
                SizeF tamanhoPontos = g.MeasureString(textoPontos, numero);
                g.DrawString(textoPontos, numero, Brushes.White, centroX - tamanhoPontos.Width / 2, y + 111);

                if (novoRecorde)
                    g.DrawString("NOVO RECORDE!", legenda, Brushes.Gold, centroX - 57, y + 164);
                else
                    g.DrawString("RECORDE: " + melhorPontuacao, legenda, Brushes.Gold, centroX - 57, y + 164);

                g.DrawString("ESPACO  -  JOGAR NOVAMENTE", legenda, Brushes.White, centroX - 129, y + 197);
                g.DrawString("ESC  -  VOLTAR AO MENU", legenda, Brushes.LightBlue, centroX - 106, y + 222);
            }
        }

        private void DesenharPausa(Graphics g)
        {
            using (SolidBrush escurecer = new SolidBrush(Color.FromArgb(155, 10, 24, 42)))
            {
                g.FillRectangle(escurecer, 0, 0, pnlJogo.Width, pnlJogo.Height);
            }

            int centroX = pnlJogo.Width / 2;
            int centroY = pnlJogo.Height / 2;

            DesenharMoldura(
                g,
                centroX - 150,
                centroY - 76,
                300,
                152,
                Color.FromArgb(255, 220, 95),
                Color.FromArgb(25, 48, 75)
            );

            using (Font titulo = new Font("Consolas", 28, FontStyle.Bold))
            using (Font legenda = new Font("Consolas", 10, FontStyle.Bold))
            {
                string texto = "PAUSA";
                SizeF tamanho = g.MeasureString(texto, titulo);
                g.DrawString(texto, titulo, Brushes.Gold, centroX - tamanho.Width / 2, centroY - 45);
                g.DrawString("P  -  CONTINUAR", legenda, Brushes.White, centroX - 75, centroY + 12);
                g.DrawString("ESC  -  MENU", legenda, Brushes.LightBlue, centroX - 65, centroY + 36);
            }
        }

        private void pnlJogo_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.None;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

            DesenharCenario(g);

            foreach (Tubo tubo in tubos)
            {
                DesenharTubo(g, tubo.Superior, true);
                DesenharTubo(g, tubo.Inferior, false);
            }

            DesenharPassaro(g);
            DesenharEfeitoPontuacao(g);
            DesenharHud(g);

            if (gameOver)
                DesenharGameOver(g);
            else if (pausado)
                DesenharPausa(g);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            temporizador.Stop();

            if (portaSerial != null)
            {
                try
                {
                    portaSerial.DataReceived -= PortaSerial_DataReceived;

                    if (portaSerial.IsOpen)
                        portaSerial.Close();

                    portaSerial.Dispose();
                }
                catch
                {
                }
            }
        }
    }
}
