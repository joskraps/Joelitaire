Feature: Installable web app
  Scenario: Joelitaire publishes its home-screen installation assets
    Given a visitor opens Joelitaire over HTTPS
    Then the app advertises a standalone launch with valid home-screen icons

  Scenario: A visitor can read account help and privacy information
    Given a visitor opens Joelitaire over HTTPS
    Then public support and privacy information is available before sign-in
