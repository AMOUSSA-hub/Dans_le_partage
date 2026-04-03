// MainWindow.xaml.cs — Le code logique de notre gestionnaire de contacts
// C'est le "code-behind" du XAML (comme le <script> dans un fichier HTML/Vue)

using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ContactManager.Data;
using ContactManager.Models;

namespace ContactManager
{
    public partial class MainWindow : Window
    {
        // === DÉPENDANCES ===
        // Le repository gère l'accès à la base de données
        private readonly ContactRepository _repo = new();

        // ObservableCollection = une liste qui NOTIFIE L'UI quand on ajoute/supprime
        // C'est comme un state React : quand ça change, le rendu se met à jour
        private ObservableCollection<Contact> _contacts = new();

        // Le contact actuellement sélectionné dans le DataGrid
        private Contact? _selectedContact;

        // =============================================
        // CONSTRUCTEUR : s'exécute au démarrage
        // =============================================
        public MainWindow()
        {
            InitializeComponent();  // Charge le XAML
            ChargerContacts();      // Charge les contacts depuis la BDD
        }

        // =============================================
        // CHARGER : Récupérer tous les contacts depuis la BDD
        // =============================================
        private void ChargerContacts()
        {                                                                                                                                                                                    
            var liste = _repo.GetAll();
            _contacts = new ObservableCollection<Contact>(liste);

            // Lier la liste au DataGrid (comme itemsSource={contacts} en React)
            dgContacts.ItemsSource = _contacts;

            // Mettre à jour le compteur
            lblCount.Text = $"{_contacts.Count} contact(s)";

            // Mettre à jour le résumé par catégorie
            MettreAJourResume();
        }

        // =============================================
        // AJOUTER : Créer un nouveau contact
        // =============================================
        private void BtnAjouter_Click(object sender, RoutedEventArgs e)
        {
            // Validation : le nom est obligatoire
            if (string.IsNullOrWhiteSpace(txtNom.Text))
            {
                MessageBox.Show(
                    "Le nom est obligatoire !",
                    "Champ manquant",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                txtNom.Focus();  // Mettre le curseur dans le champ nom
                return;
            }


            // Validation : format email
            if (!IsValidEmail(txtEmail.Text))
            {
                MessageBox.Show(
                    "Le format de l'email est invalide. Utilise nom@domaine.com",
                    "Format email",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                txtEmail.Focus();
                return;
            }

            // Créer l'objet Contact
            var contact = new Contact
            {
                Nom = txtNom.Text.Trim(),        // Trim() enlève les espaces avant/après
                Email = txtEmail.Text.Trim(),
                Telephone = txtTel.Text.Trim(),
                Categorie = (cmbCategorie.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? ""
            };

            // Sauvegarder dans la base de données
            _repo.Add(contact);

            // Ajouter à la liste affichée (le DataGrid se met à jour automatiquement)
            _contacts.Add(contact);

            // Vider le formulaire et mettre à jour le compteur
            ViderFormulaire();
            lblCount.Text = $"{_contacts.Count} contact(s)";

            // Mettre à jour le résumé par catégorie
            MettreAJourResume();
        }

        // =============================================
        // MODIFIER : Mettre à jour un contact existant
        // =============================================
        private void BtnModifier_Click(object sender, RoutedEventArgs e)
        {
            // Vérifier qu'un contact est sélectionné
            if (_selectedContact == null)
            {
                MessageBox.Show(
                    "Sélectionne un contact dans la liste d'abord !",
                    "Aucune sélection",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            // Validation
            if (string.IsNullOrWhiteSpace(txtNom.Text))
            {
                MessageBox.Show("Le nom est obligatoire !", "Champ manquant",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }


            if (string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Show("L'email est obligatoire !", "Champ manquant",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtEmail.Focus();
                return;
            }

            if (!IsValidEmail(txtEmail.Text))
            {
                MessageBox.Show("Le format de l'email est invalide. Utilise nom@domaine.com", "Format email",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtEmail.Focus();
                return;
            }

            // Mettre à jour les propriétés du contact sélectionné
            _selectedContact.Nom = txtNom.Text.Trim();
            _selectedContact.Email = txtEmail.Text.Trim();
            _selectedContact.Telephone = txtTel.Text.Trim();
            _selectedContact.Categorie = (cmbCategorie.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

            // Sauvegarder dans la BDD
            _repo.Update(_selectedContact);

            // Rafraîchir la liste (nécessaire car Contact n'implémente pas INotifyPropertyChanged)
            ChargerContacts();
            ViderFormulaire();
        }

        // =============================================
        // SUPPRIMER : Effacer un contact
        // =============================================
        private void BtnSupprimer_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedContact == null)
            {
                MessageBox.Show(
                    "Sélectionne un contact dans la liste d'abord !",
                    "Aucune sélection",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            // Demander confirmation (comme confirm() en JavaScript)
            var result = MessageBox.Show(
                $"Supprimer le contact \"{_selectedContact.Nom}\" ?",
                "Confirmer la suppression",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                // Supprimer de la BDD
                _repo.Delete(_selectedContact.Id);

                // Supprimer de la liste affichée (le DataGrid se met à jour)
                _contacts.Remove(_selectedContact);

                ViderFormulaire();
                lblCount.Text = $"{_contacts.Count} contact(s)";

                // Mettre à jour le résumé par catégorie
                MettreAJourResume();
            }
        }

        // =============================================
        // SÉLECTION : Quand l'utilisateur clique sur un contact dans le DataGrid
        // =============================================
        private void DgContacts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Récupérer le contact sélectionné
            _selectedContact = dgContacts.SelectedItem as Contact;

            if (_selectedContact != null)
            {
                // Remplir le formulaire avec les données du contact sélectionné
                txtNom.Text = _selectedContact.Nom;
                txtEmail.Text = _selectedContact.Email;
                txtTel.Text = _selectedContact.Telephone;

                // Sélectionner la catégorie dans le ComboBox
                foreach (ComboBoxItem item in cmbCategorie.Items)
                {
                    if (item.Content.ToString() == _selectedContact.Categorie)
                    {
                        cmbCategorie.SelectedItem = item;
                        break;
                    }
                }
            }
        }

        // =============================================
        // RECHERCHE : Filtrer les contacts en temps réel
        // =============================================
        private void TxtRecherche_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = txtRecherche.Text.Trim();

            // Si la recherche est vide, afficher tous les contacts
            // Sinon, filtrer avec la méthode Search du repository
            var resultats = string.IsNullOrEmpty(query)
                ? _repo.GetAll()
                : _repo.Search(query);

            _contacts = new ObservableCollection<Contact>(resultats);
            dgContacts.ItemsSource = _contacts;
            lblCount.Text = $"{_contacts.Count} contact(s)";
            MettreAJourResume();
        }

        // =============================================
        // VIDER : Remettre le formulaire à zéro
        // =============================================
        private void BtnVider_Click(object sender, RoutedEventArgs e)
        {
            ViderFormulaire();
        }

        /// <summary>
        /// Vide tous les champs du formulaire et désélectionne le contact.
        /// </summary>
        private void ViderFormulaire()
        {
            txtNom.Text = "";
            txtEmail.Text = "";
            txtTel.Text = "";
            cmbCategorie.SelectedIndex = -1;
            _selectedContact = null;
            dgContacts.SelectedItem = null;
        }

        // =============================================
        // METTRE À JOUR RÉSUMÉ : Afficher le comptage par catégorie
        // =============================================
        private void MettreAJourResume()
        {
            // Récupérer le nombre de contacts par catégorie
            var countsParCategorie = _repo.GetCountByCategorie();

            // Construire le texte du résumé
            var parts = new List<string>();

            // Ajouter chaque catégorie trouvée
            foreach (var kvp in countsParCategorie)
            {
                if (string.IsNullOrEmpty(kvp.Key))
                {
                    parts.Add($"Sans catégorie: {kvp.Value}");
                }
                else
                {
                    parts.Add($"{kvp.Key}: {kvp.Value}");
                }
            }

            // Si aucun contact, afficher un message vide
            if (parts.Count == 0)
            {
                lblResumenCategories.Text = "";
                return;
            }

            // Assembler le texte final
            string resume = string.Join(" | ", parts);
            lblResumenCategories.Text = resume;
        }

        // =============================================
        // EXPORT CSV : Exporter tous les contacts en CSV
        // =============================================
        private void BtnExporterCsv_Click(object sender, RoutedEventArgs e)
        {
            // Récupérer tous les contacts
            var contacts = _repo.GetAll();

            // Ouvrir la boîte de dialogue "Enregistrer sous"
            var dialog = new SaveFileDialog
            {
                Filter = "Fichiers CSV (*.csv)|*.csv",
                DefaultExt = "csv",
                FileName = "contacts"
            };

            if (dialog.ShowDialog() == true)
            {
                // Construire le contenu CSV
                var lignes = new List<string>();
                lignes.Add("Nom,Email,Telephone,Categorie"); // En-tête

                foreach (var contact in contacts)
                {
                    // Échapper les virgules dans les valeurs avec des guillemets
                    lignes.Add($"\"{contact.Nom}\",\"{contact.Email}\",\"{contact.Telephone}\",\"{contact.Categorie}\"");
                }

                // Écrire dans le fichier
                try
                {
                    File.WriteAllLines(dialog.FileName, lignes, System.Text.Encoding.UTF8);

                    MessageBox.Show(
                        $"Export réussi ! Fichier sauvegardé dans :\n{dialog.FileName}",
                        "Export CSV",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Erreur lors de l'export : {ex.Message}",
                        "Erreur",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                var addr = new System.Net.Mail.MailAddress(email.Trim());
                return addr.Address.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}