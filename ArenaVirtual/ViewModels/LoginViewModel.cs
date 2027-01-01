using ArenaVirtual.Services;
using ArenaVirtual.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using Microsoft.Maui.ApplicationModel;
using System;
using System.Threading.Tasks;

namespace ArenaVirtual.ViewModels {
    public partial class LoginViewModel(
        IAlertService alertService,
        UsuarioService usuarioService,
        SyncService syncService,
        ConnectivityService connectivityService,
        IServiceProvider serviceProvider
    ) : ObservableObject {

        [ObservableProperty]
        private string email = string.Empty;

        [ObservableProperty]
        private string senha = string.Empty;

        [ObservableProperty]
        private bool isBusy = false;

        [ObservableProperty]
        private bool isOffline = false;

        [ObservableProperty]
        private bool isDarkMode = true;

        public void UpdateConnectivityStatus() {
            IsOffline = !connectivityService.IsConnected;
            //Debug.WriteLine($"[LoginViewModel] Status de conectividade atualizado. Está offline: {IsOffline}");
        }

        [RelayCommand]
        private async Task Login() {

            IsBusy = true;

            try {
                // 1) Online primeiro: a API valida a senha e a sincronização baixa o usuário.
                if (!IsOffline) {
                    var usuarioOnline = await usuarioService.AutenticarOnline(Email, Senha);
                    if (usuarioOnline != null) {
                        SessaoService.Instancia.Login(usuarioOnline);
                        App.CurrentUser = usuarioOnline;
                        Application.Current.MainPage = new AppShell(App.CurrentUser, serviceProvider);
                        return;
                    }
                }

                // 2) Offline: sem conexão, ou a API recusou. Valida pelo hash salvo no dispositivo.
                var usuarioOffline = await usuarioService.AutenticarOffline(Email, Senha);
                if (usuarioOffline != null) {
                    SessaoService.Instancia.Login(usuarioOffline);
                    App.CurrentUser = usuarioOffline;
                    Application.Current.MainPage = new AppShell(App.CurrentUser, serviceProvider);
                    return;
                }

                await alertService.DisplayAlert("Erro", "E-mail ou senha inválidos. Sem internet, só funciona com login feito antes neste dispositivo.", "OK");
                return;

            } catch (Exception ex) {
                //Debug.WriteLine($"[LoginViewModel] Erro no processo de login/sincronização: {ex}");
                await alertService.DisplayAlert("Erro", "Ocorreu um erro. Tente novamente ou verifique sua conexão.", "OK");
            } finally {
                IsBusy = false;
                //Debug.WriteLine("[LoginViewModel] Login encerrado. IsBusy = false");
            }
        }

        [RelayCommand]
        private async Task IrParaRegistro() {
            //Debug.WriteLine("[LoginViewModel] Navegação para registro acionada.");
            var localServiceProvider = Application.Current?.Handler?.MauiContext?.Services;
            if (localServiceProvider != null) {
                var registerPage = localServiceProvider.GetService<RegisterPage>();
                if (registerPage != null && Application.Current?.Windows.Count > 0) {
                    //Debug.WriteLine("[LoginViewModel] Página de registro encontrada. Navegando...");
                    Application.Current.Windows[0].Page = registerPage;
                } else {
                    //Debug.WriteLine("[LoginViewModel] ERRO: Página de registro não encontrada.");
                    await alertService.DisplayAlert("Erro", "Página de registro não pôde ser carregada. Contate o suporte.", "OK");
                }
            } else {
                //Debug.WriteLine("[LoginViewModel] ERRO: Services do app não disponíveis.");
                await alertService.DisplayAlert("Erro", "Serviços do aplicativo não disponíveis. Contate o suporte.", "OK");
            }
        }

        [RelayCommand]
        private void ToggleTheme() {
            if (Application.Current != null) {
                //Debug.WriteLine($"[THEME DEBUG] 1. IsDarkMode ANTES do clique: {IsDarkMode}");
                IsDarkMode = !IsDarkMode;
                //Debug.WriteLine($"[THEME DEBUG] 2. IsDarkMode DEPOIS de inverter: {IsDarkMode}");
                Application.Current.UserAppTheme = IsDarkMode ? AppTheme.Dark : AppTheme.Light;
                //Debug.WriteLine($"[THEME DEBUG] 3. Tema aplicado: {Application.Current.UserAppTheme}");
            } else {
                //Debug.WriteLine("[THEME DEBUG] ERRO: Application.Current é nulo.");
            }
        }
    }
}
