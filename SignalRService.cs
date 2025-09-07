using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace SchoolSecurityApp
{
    public class SignalRService
    {
        private HubConnection _connection;

        public async Task ConnectAsync(string tckn)
        {
            _connection = new HubConnectionBuilder()
                //.WithUrl($"http://127.0.0.1:5000/notificationHub?tckn={tckn}")
                .WithUrl($"https://schoolserver20250719161913-dedagwd7c2hvhag7.canadacentral-01.azurewebsites.net/notificationHub?tckn={tckn}")
                .WithAutomaticReconnect()
                .Build();

            _connection.On<string>("OpenDoor", (message) =>
            {
                _ = Task.Run(() => HandleOpenDoor());
            });

            // "OpenPark" mesajı geldiğinde yapılacak işlemler
            _connection.On<string>("OpenPark", (message) =>
            {
                _ = Task.Run(() => HandleOpenPark());
            });

            await _connection.StartAsync();
        }

        public async void Disconnect()
        {
            // SignalR bağlantısını sonlandır
            await _connection.StopAsync();
        }

        public async Task HandleOpenDoor()
        {
            try
            {
                var nodeMcuIp = "http://192.168.1.188"; // NodeMCU IP adresi
                using var client = new HttpClient();
                var response = await client.GetAsync($"{nodeMcuIp}/open-door");

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Kapı açma isteği NodeMCU'ya gönderildi.");
                }
                else
                {
                    Console.WriteLine("Kapı açma isteği başarısız.");
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Error Kapı açma isteği başarısız. " + e.Message);
            }
            
        }

        public async Task HandleOpenPark()
        {
            try
            {
                var nodeMcuIp = "http://192.168.1.189"; // NodeMCU IP adresi
                using var client = new HttpClient();
                var response = await client.GetAsync($"{nodeMcuIp}/open-door");

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Park açma isteği NodeMCU'ya gönderildi.");
                }
                else
                {
                    Console.WriteLine("Park açma isteği başarısız.");
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Error Park açma isteği başarısız. " + e.Message);
            }
        }
    }
}
