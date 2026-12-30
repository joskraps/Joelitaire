Feature: Public Joelitaire pages
  Scenario: A visitor reads the homepage and rules without JavaScript
    Given a visitor opens Joelitaire over HTTPS
    Then the homepage and guide are readable with JavaScript disabled
    And both public pages are listed in the sitemap

  Scenario: A visitor enters the game or uses an existing link
    Given a visitor opens Joelitaire over HTTPS
    Then they can open the game from the homepage
    And an existing account help link opens the same game route
