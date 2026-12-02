/**
 * @format
 */

import { AppRegistry } from 'react-native';
import App from './App';
import { name as appName } from './app.json';
import { Extensions } from './src/extensions';

AppRegistry.registerComponent(appName, () => App);
Extensions.logLine(
  `${Extensions.longLine}\n${Extensions.linePrefix}Starting application: ${Extensions.appTitle}`,
);
