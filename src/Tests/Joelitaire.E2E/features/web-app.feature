Feature: Installable web app
  Scenario: Joelitaire publishes its home-screen installation assets
    Given a visitor opens Joelitaire over HTTPS
    Then the app advertises a standalone launch with valid home-screen icons
