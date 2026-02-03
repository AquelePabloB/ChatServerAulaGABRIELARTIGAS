using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ChatServer
{
    // Este delegate é necessario para especificar os parametros
    // que estamos passando com o nosso evento
    public delegate void StatusChangedEventHandler(object sender, StatusChangedEventArgs e);
    internal class Servidor
    {
        // Esta hash table armazena os usuarios e as conexões
        // (acessado/ consultado por usuario)
        public static Hashtable htUsuarios = new Hashtable(30); // 30 usuarios , limite definido

        // Esta hash table armazena os usuarios e as conexões
        // (acessado/ consultado por conexão)
        public static Hashtable htConexoes = new Hashtable(30); // 30 conexoes , limite definido

        // Armazena o endereço IP passado
        private IPAddress enderecoIP;
        private int portaHost;
        private TcpClient tcpCliente;

        // O evento e o seu argumento irá notificar o formulário
        // Quando um usuário se conecta, desconecta, envia mensagem, etc.
        public static event StatusChangedEventHandler StatusChanged;
        private static StatusChangedEventArgs e;


        // O construtor define o endereço IP para aquele retornado pela instanciação do objeto
        public Servidor(IPAddress endereco, int porta)
        {
            enderecoIP = endereco;
            portaHost = porta;
        }

        // A thread que ira tratar o escutador de conexões
        private Thread thdListener;

        // O objeto TCP que escuta as conexões
        private TcpListener tlsCliente;

        // Irá dizer ao laço while para manter a monitoração das conexões
        bool ServRodando = false;

        // Inclui o usuario nas tabelas Hash
        public static void IncluiUsuario(TcpClient tcpUsuario, string strUsername)
        {
            // Primeiro inclui o nome e conexão associada para ambas as hash tables
            Servidor.htUsuarios.Add(strUsername, tcpUsuario);
            Servidor.htConexoes.Add(tcpUsuario, strUsername);

            // Informa a nova conexão para todos os usuários e para o formulario do servidor
            EnviaMensagemAdmin(htConexoes[tcpUsuario] + " Entrou...");

        }

        public static void RemoveUsuario(TcpClient tcpUsuario)
        {
            // Se o usuário existir
            if (htConexoes[tcpUsuario] != null )
            {
                // Primeiro mostra a informação e informa os outros usuários sobre a conexão
                EnviaMensagemAdmin(htConexoes[tcpUsuario] + " Saiu...");

                // Remove o usuário da hash table
                Servidor.htUsuarios.Remove(Servidor.htConexoes[tcpUsuario]);
                Servidor.htConexoes.Remove(tcpUsuario);
            }
        }

        // Este evento é chamado quando queremos disparar o evento StatusChanged
        public static void OnStatusChanged(StatusChangedEventArgs e)
        {
            StatusChangedEventHandler statusHandler = StatusChanged;

            if (statusHandler != null)
            {
                // invoca o delegate
                statusHandler(null, e);
            }
        }

        public static void EnviaMensagemAdmin(string Mensagem)
        {
            StreamWriter swSenderSender;

            // Exibe primeiro na aplicação
            e = new StatusChangedEventArgs("Administrador: " + Mensagem);
            OnStatusChanged(e);

            // Cria um array de clientes TCPs do tamanho do numero de clientes existentes
            TcpClient[] tcpClientes = new TcpClient[Servidor.htUsuarios.Count];

            // Copia os objetos TcpClient no array
            Servidor.htUsuarios.Values.CopyTo(tcpClientes, 0);

            // Percorre a lista de clientes TCP
            for (int i = 0; i < tcpClientes.Length; i++)
            {
                // Tenta enviar uma mensagem para cada cliente
                try
                {
                    // Se a mensagem estiver em branco ou a conexão for nula sai...
                    if (Mensagem.Trim() == "" || tcpClientes[i] == null)
                    {
                        continue;
                    }

                    // Envia a mensagem para o usuario atual no laço
                    swSenderSender = new StreamWriter(tcpClientes[i].GetStream());
                    swSenderSender.WriteLine("Administrador: " + Mensagem);
                    swSenderSender.Flush();
                    swSenderSender = null;
                }
                catch
                {
                    // Se houver um problema , o usuario não existe, então remove-o
                    RemoveUsuario(tcpClientes[i]);
                }
            }

        }

        // Envia mensagens de um usuario para todos os outros

        public static void EnviaMensagem(string Origem, string Mensagem)
        {
            StreamWriter swSenderSender;

            // Primeiro exibe a mensagem na aplicação
            e = new StatusChangedEventArgs(Origem + " disse : " + Mensagem);
            OnStatusChanged(e);

            // Cria um array de cliente TCPs do tamanho do numero de clientes existentes
            TcpClient[] tcpClientes = new TcpClient[Servidor.htUsuarios.Count];

            // Copia os objetos TcpClient no array
            Servidor.htUsuarios.Values.CopyTo(tcpClientes, 0);

            // Percorre a lista de clientes TCP
            for (int i = 0; i < tcpClientes.Length; i++)
            {
                // Tenta enviar uma mensagem para cada cliente
                try
                {
                    // Se a mensagem estiver em branco ou a conexão for nula sai...
                    if (Mensagem.Trim() == "" || tcpClientes[i] == null)
                    {
                        continue;
                    }

                    // Envia a mensagem para o usuario atual no laço
                    swSenderSender = new StreamWriter(tcpClientes[i].GetStream());
                    swSenderSender.WriteLine(Origem + "Disse: " + Mensagem);
                    swSenderSender.Flush();
                    swSenderSender = null;
                }
                catch
                {
                    // Se houver um problema , o usuario não existe, então remove-o
                    RemoveUsuario(tcpClientes[i]);
                }
            }
        }

        public void IniciaAtendimento()
        {
            try
            {
                // Pega o IP
                IPAddress ipLocal = enderecoIP;
                int portaLocal = portaHost;

                // Cria um objeto TCP listener usando o IP do Servidor e porta definidas
                tlsCliente = new TcpListener(ipLocal, portaLocal);

                // Inicia o TCP Listener e escuta as conexões
                tlsCliente.Start();

                // O laço while verifica se o servidor está rodando antes de checar as conexões
                ServRodando = true;

                // Inicia uma thread que hospeda o listener
                thdListener = new Thread(MantemAtendimento);
                thdListener.IsBackground = true; // Assim quando o programa fechar ele mata a thread
                thdListener.Start();
            }
            catch (Exception ex)
            {

            }
        }

        private void MantemAtendimento()
        {
            //Enquanto o servidor estiver rodando
            while (ServRodando)
            {
                // Aceita uma conexão pendente
                tcpCliente = tlsCliente.AcceptTcpClient();

                // Cria uma nove instancia da conexao
                Conexao newConnection = new Conexao(tcpCliente);
            }
        }
    }
}
