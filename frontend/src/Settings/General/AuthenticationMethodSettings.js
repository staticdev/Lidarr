import PropTypes from 'prop-types';
import React from 'react';
import FormsAuthenticationSettings from './FormsAuthenticationSettings';
import OidcAuthenticationSettings from './OidcAuthenticationSettings';

function AuthenticationMethodSettings({
  authenticationMethod,
  username,
  password,
  passwordConfirmation,
  oidcAuthority,
  oidcClientId,
  oidcClientSecret,
  oidcUserIdentifier,
  oidcScopes,
  showValidationWarnings,
  onInputChange
}) {
  switch (authenticationMethod?.value) {
    case 'forms':
      return (
        <FormsAuthenticationSettings
          username={username}
          password={password}
          passwordConfirmation={passwordConfirmation}
          showValidationWarnings={showValidationWarnings}
          onInputChange={onInputChange}
        />
      );
    case 'oidc':
      return (
        <OidcAuthenticationSettings
          oidcAuthority={oidcAuthority}
          oidcClientId={oidcClientId}
          oidcClientSecret={oidcClientSecret}
          oidcUserIdentifier={oidcUserIdentifier}
          oidcScopes={oidcScopes}
          showValidationWarnings={showValidationWarnings}
          onInputChange={onInputChange}
        />
      );
    default:
      return null;
  }
}
AuthenticationMethodSettings.propTypes = {
  authenticationMethod: PropTypes.object,
  username: PropTypes.object,
  password: PropTypes.object,
  passwordConfirmation: PropTypes.object,
  oidcAuthority: PropTypes.object,
  oidcClientId: PropTypes.object,
  oidcClientSecret: PropTypes.object,
  oidcUserIdentifier: PropTypes.object,
  oidcScopes: PropTypes.object,
  showValidationWarnings: PropTypes.bool,
  onInputChange: PropTypes.func
};

export default AuthenticationMethodSettings;
