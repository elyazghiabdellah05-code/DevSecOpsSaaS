# Exemple de code volontairement vulnerable

Ce dossier contient AuditProbeController.cs, un contrôleur écrit pour
déclencher des scanners de sécurité (Gitleaks, CodeQL) afin de vérifier qu'ils
détectent bien les failles.

- Il n'est PAS compilé avec la solution (hors du projet DevSecOpsSaaS).
- Il ne doit jamais être déployé.
- La clé AWS qu'il contient est une clé d'exemple publique et non valide.
