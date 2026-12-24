using System;
using System.Windows;
namespace JadeTable
{
    static class Program
    {
        [STAThread]
        public static void Main()
        {
            var app=new Application();
            app.Run(new Table());
        }
    }
}
