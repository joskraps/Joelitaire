Feature: Friends and multiplayer invitations
  Scenario: Two friends connect and open the same directly invited game
    Given a player creates an account and signs in
    When the player searches for a second player and sends a friend request
    Then the second player accepts their friend request
    When the first player invites the friend to a competition
    Then the friend accepts the invitation and both players open the same room
