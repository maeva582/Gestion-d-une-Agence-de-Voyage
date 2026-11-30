namespace AgenceVoyage.Shared;

// Listes de valeurs partagées entre le serveur et le client WPF.

public enum RoleUtilisateur { Client, Chauffeur, Controleur, Support, Comptable, Administrateur }

public enum CategoriePassager { Adulte, Enfant, Bebe }

public enum TypeBus { Classique, Vip }

public enum EtatBus { EnService, EnPanne, EnEntretien }

public enum StatutDepart { Programme, EnCours, Retarde, EnPanne, Termine, Annule }

public enum StatutReservation { EnAttente, Confirmee, Annulee, Expiree }

public enum StatutBillet { Valide, Embarque, Absent, Annule }

public enum TypeBagage { Cabine, Soute }

public enum ModePaiement { MobileMoney, Carte }

public enum StatutPaiement { EnAttente, Reussi, Echoue }

public enum StatutRemboursement { EnAttente, Valide, Effectue, Refuse }

public enum StatutPanne { Signalee, EnCours, Resolue }

public enum TypeNotification { Confirmation, Rappel, Retard, Panne, ListeAttente, Autre }

public enum StatutReclamation { Ouverte, EnCours, Resolue }
